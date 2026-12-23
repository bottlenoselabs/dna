#!/usr/bin/env dotnet
#:include StopSignal.cs
#:include StopSignal.Windows.cs
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

const double FirstWaitSeconds = 0.5;
const double LongestWaitSeconds = 16;
const int MostSecondsToStart = 30;
const int MostSecondsToStop = 10;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: dotnet StopGame.cs <name> <program> [arguments]");
    return 1;
}

if (!OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS())
{
    Console.Error.WriteLine("StopGame.cs only works on Windows and macOS: a game on Linux doesn't catch Ctrl+C.");
    return 1;
}

var name = args[0];
var folder = Directory.CreateTempSubdirectory("stop-game-").FullName;
var recordingPath = Path.Combine(folder, "recording.txt");
var outputPath = Path.Combine(folder, "output.log");
try
{
    for (var waitSeconds = FirstWaitSeconds; waitSeconds <= LongestWaitSeconds; waitSeconds *= 2)
    {
        var exitCode = PlayAndStop(TimeSpan.FromSeconds(waitSeconds));
        var output = File.ReadAllText(outputPath);
        Console.WriteLine($"== {name}, stopped with Ctrl+C after {waitSeconds} seconds: exit code {exitCode?.ToString(CultureInfo.InvariantCulture) ?? "none"}");
        Console.Write(output);

        var lastFrame = Regex.Match(output, @"stops after frame (\d+), because it was asked to with Ctrl\+C").Groups[1].Value;
        var problems = FindProblems(exitCode, output, lastFrame);
        if (problems.Count != 0)
        {
            problems.ForEach(problem => Console.WriteLine($"::error::{name} {problem}"));
            return 1;
        }

        if (lastFrame != "0")
        {
            return 0;
        }
    }

    Console.WriteLine($"::error::{name} didn't play a frame in {LongestWaitSeconds} seconds.");
    return 1;
}
finally
{
    Directory.Delete(folder, recursive: true);
}

int? PlayAndStop(TimeSpan wait)
{
    using var output = File.OpenHandle(outputPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
    var startInfo = new ProcessStartInfo(args[1], [.. args.Skip(2), "--no-window", "--frame-time", "0.0166667", "--record-input", recordingPath])
    {
        StandardOutputHandle = output,
        StandardErrorHandle = output
    };
    if (OperatingSystem.IsWindows())
    {
        startInfo.CreateNewProcessGroup = true;
    }

    File.Delete(recordingPath);
    using var process = Process.Start(startInfo)!;
    var startTime = Stopwatch.StartNew();
    while (!File.Exists(recordingPath) && startTime.Elapsed.TotalSeconds < MostSecondsToStart)
    {
        if (process.WaitForExit(TimeSpan.FromMilliseconds(10)))
        {
            return process.ExitCode;
        }
    }

    if (!process.WaitForExit(wait))
    {
        StopSignal.Send(process);
        if (!process.WaitForExit(TimeSpan.FromSeconds(MostSecondsToStop)))
        {
            process.Kill();
            process.WaitForExit();
            return null;
        }
    }

    return process.ExitCode;
}

List<string> FindProblems(
    int? exitCode,
    string output,
    string lastFrame)
{
    if (exitCode == null)
    {
        return [$"didn't stop within {MostSecondsToStop} seconds of Ctrl+C."];
    }

    var problems = new List<string>();
    if (exitCode != 0)
    {
        problems.Add($"ended with exit code {exitCode}, not 0, when it was stopped with Ctrl+C.");
    }

    foreach (Match problem in Regex.Matches(output, "^((.* )?(warn|fail|crit): |leak: ).*", RegexOptions.Multiline))
    {
        problems.Add($"wrote a problem when it was stopped with Ctrl+C: {problem.Value}");
    }

    if (lastFrame.Length == 0)
    {
        problems.Add("didn't say that it stopped because of Ctrl+C.");
        return problems;
    }

    var recording = File.Exists(recordingPath) ? File.ReadAllLines(recordingPath) : [];
    var frameCount = recording.Count(line => line.Contains(" Time ", StringComparison.Ordinal));
    var lastRecordedFrame = recording.LastOrDefault("0").Split(' ')[0];
    if (lastRecordedFrame != lastFrame || frameCount.ToString(CultureInfo.InvariantCulture) != lastFrame)
    {
        problems.Add($"stopped after frame {lastFrame}, but recorded {frameCount} frames, and its last line is for frame {lastRecordedFrame}: the recording wasn't written to the end.");
    }

    return problems;
}
