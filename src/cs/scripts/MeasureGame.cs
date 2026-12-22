#!/usr/bin/env dotnet
#:include GameBuilds.cs
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

const string MainOption = "--main";
const int RunCount = 3;
const int SecondsAfterBuilding = 30;
const int SecondsBetweenRuns = 10;
const int MostRests = 30;

if (args.Length is not (2 or 3) || (args.Length == 3 && args[2] != MainOption))
{
    Console.Error.WriteLine($"Usage: dotnet MeasureGame.cs <game, such as games/PlanetOS> <recording> [{MainOption}]");
    return 1;
}

if (!OperatingSystem.IsMacOS())
{
    Console.Error.WriteLine("This only measures on a Mac.");
    return 1;
}

var recording = Path.GetFullPath(args[1]);
var root = GameBuilds.FindRoot();
var builds = new GameBuilds(args[0], root);
var hasMain = args.Length == 3;
Console.WriteLine($"{Read("sysctl", "-n", "machdep.cpu.brand_string")}, {File.ReadLines(recording).Count(line => line.Split(' ').ElementAtOrDefault(1) == "Time")} frames. The logs are in {builds.TempFolder}");
try
{
    if (!(hasMain ? builds.BuildBranchAndMain() : builds.BuildBranch()))
    {
        return 1;
    }

    Thread.Sleep(TimeSpan.FromSeconds(SecondsAfterBuilding));
    var isPassed = true;
    for (var run = 1; run <= RunCount; run++)
    {
        if (hasMain && !Replay(builds.Main, "main", run, ref isPassed))
        {
            return 1;
        }

        if (!Replay(builds.Branch, "branch", run, ref isPassed))
        {
            return 1;
        }
    }

    var hasShares = (!hasMain || WriteTable("main")) & WriteTable("branch");
    return isPassed && hasShares ? 0 : 1;
}
finally
{
    builds.RemoveMain();
}

bool Replay(
    string program,
    string build,
    int run,
    ref bool isPassed)
{
    if (!Rest())
    {
        return false;
    }

    var load = Read("sysctl", "-n", "vm.loadavg").Split(' ')[1];
    var logName = $"{build}-{run}";
    var exitCode = builds.Start(root, logName, "taskpolicy", ["-a", program, "--no-window", "--replay-input", recording, "--hard-budgets"]);
    Console.WriteLine($"{build}, run {run}: exit code {exitCode}, load average {load}, thermal level {ReadThermalLevel()} after it");
    if (exitCode == 0)
    {
        return true;
    }

    isPassed = false;
    var log = File.ReadAllText(builds.GetLogPath(logName));
    Console.WriteLine(log);
    if (!log.Contains("The replay stops at frame", StringComparison.Ordinal))
    {
        return true;
    }

    Console.Error.WriteLine("The recording is of another version of the game. Record it again, or take its State lines out.");
    return false;
}

bool Rest()
{
    for (var i = 0; i < MostRests; i++)
    {
        Thread.Sleep(TimeSpan.FromSeconds(SecondsBetweenRuns));
        if (ReadThermalLevel() == "0")
        {
            return true;
        }
    }

    Console.Error.WriteLine($"The computer is still at thermal level {ReadThermalLevel()} after {MostRests * SecondsBetweenRuns} seconds of rest.");
    return false;
}

bool WriteTable(string build)
{
    var names = new List<string>();
    var budgets = new Dictionary<string, string>();
    var shares = new Dictionary<string, List<double>>();
    for (var run = 1; run <= RunCount; run++)
    {
        var counts = new Dictionary<string, int>();
        foreach (Match match in Regex.Matches(File.ReadAllText(builds.GetLogPath($"{build}-{run}")), @"The block '(.*)' took ([\d.]+)% of the frame on average, .* budget of ([\d.]+)%"))
        {
            var block = match.Groups[1].Value;
            var count = counts[block] = counts.GetValueOrDefault(block) + 1;
            var name = count == 1 ? $"`{block}`" : $"`{block}` ({count})";
            if (!shares.TryGetValue(name, out var blockShares))
            {
                names.Add(name);
                blockShares = shares[name] = [];
            }

            budgets[name] = match.Groups[3].Value;
            blockShares.Add(double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        }
    }

    if (names.Count == 0)
    {
        Console.Error.WriteLine($"The game logged no shares for {build}. If its commit is from before the profiler logged them, rebase the branch.");
        return false;
    }

    Console.WriteLine($"\n| Block on {build} | Budget | Share |\n|---|---|---|");
    foreach (var name in names)
    {
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"| {name} | {budgets[name]}% | {shares[name].Min():F2}% to {shares[name].Max():F2}% |"));
    }

    return true;
}

static string ReadThermalLevel()
{
    return Read("notifyutil", "-g", "com.apple.system.thermalpressurelevel").Split(' ')[^1];
}

static string Read(string program, params string[] arguments)
{
    var startInfo = new ProcessStartInfo(program, arguments)
    {
        RedirectStandardOutput = true
    };
    using var process = Process.Start(startInfo)!;
    var output = process.StandardOutput.ReadToEnd().Trim();
    process.WaitForExit();
    return output;
}
