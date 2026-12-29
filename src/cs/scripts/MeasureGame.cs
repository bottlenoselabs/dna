#!/usr/bin/env dotnet
#:include GameBuilds.cs
#:include Computer.cs
#:include Computer.Linux.cs
#:include Computer.MacOS.cs
#:include Computer.Windows.cs
#:include Heat.cs
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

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

var root = GameBuilds.FindRoot();
var builds = new GameBuilds(args[0], root);
var recording = Path.Combine(builds.TempFolder, "recording.txt");
if (!builds.ConvertToText(Path.GetFullPath(args[1]), recording))
{
    return 1;
}

var hasMain = args.Length == 3;
Console.WriteLine($"{Computer.ReadName()}, {File.ReadLines(recording).Count(line => line.Split(' ').ElementAtOrDefault(1) == "Time")} frames. The logs are in {builds.TempFolder}");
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

    var load = Computer.ReadLoad();
    var logName = $"{build}-{run}";
    string[] command = [program, "--no-window", "--replay-input", recording, "--hard-budgets"];
    if (OperatingSystem.IsMacOS())
    {
        command = ["taskpolicy", "-a", .. command];
    }

    var exitCode = builds.Start(root, logName, command[0], command[1..]);
    Console.WriteLine($"{build}, run {run}: exit code {exitCode}, {load} before it, {Computer.ReadHeat().Text} after it");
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

    Console.Error.WriteLine("The recording is of another version of the game. Record it again, or take the State lines out of a copy that is text.");
    return false;
}

bool Rest()
{
    for (var i = 0; i < MostRests; i++)
    {
        Thread.Sleep(TimeSpan.FromSeconds(SecondsBetweenRuns));
        if (Computer.ReadHeat().IsSlowed != true)
        {
            return true;
        }
    }

    Console.Error.WriteLine($"The computer is still slowed by heat after {MostRests * SecondsBetweenRuns} seconds of rest.");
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
        var log = File.ReadAllText(builds.GetLogPath($"{build}-{run}"));
        foreach (Match match in Regex.Matches(log, @"The block '(.*)' took ([\d.]+)% of the frame on average, .* budget of ([\d.]+)%"))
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
