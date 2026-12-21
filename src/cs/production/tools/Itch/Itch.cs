#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

if (args.Length < 2 || args.Length > 3 || (args.Length == 3 && args[2] != "--dry-run"))
{
    Console.Error.WriteLine("Usage: dotnet Itch.cs <game folder> <itch.io page, such as user/game> [--dry-run]");
    return 1;
}

var gameFolder = Path.GetFullPath(args[0]);
var itchPage = args[1];
var isDryRun = args.Length == 3;
var projects = Directory.GetFiles(gameFolder, "*.csproj");
if (projects.Length != 1)
{
    Console.Error.WriteLine($"error: {gameFolder} should have one project file, and it has {projects.Length}.");
    return 1;
}

var project = projects[0];
if (!TryRun("git", ["-C", gameFolder, "status", "--porcelain"], out var changes))
{
    return 1;
}

if (!isDryRun && changes.Length != 0)
{
    Console.Error.WriteLine("error: Commit or remove the changes first, so the build is the commit it says it is:");
    Console.Error.WriteLine(changes);
    return 1;
}

if (!TryRun("dotnet", ["msbuild", project, "-t:GameVersion", "-getProperty:GameVersion"], out var version))
{
    return 1;
}

if (!TryRun("git", ["-C", gameFolder, "rev-parse", "--show-toplevel"], out var repositoryFolder))
{
    return 1;
}

var runtimeIdentifier = RuntimeInformation.RuntimeIdentifier;
var channel = runtimeIdentifier.Replace("win-", "windows-", StringComparison.Ordinal);
var publishFolder = Path.Combine(repositoryFolder, "artifacts", "itch", Path.GetFileName(gameFolder), runtimeIdentifier);
if (Directory.Exists(publishFolder))
{
    Directory.Delete(publishFolder, true);
}

Console.WriteLine($"Publishing {Path.GetFileName(gameFolder)} {version} for {runtimeIdentifier}");
var publishArguments = new[] { "publish", project, "-c", "Release", "-p:IsEnabledPlatformPackaging=true", "-o", publishFolder };
if (Start("dotnet", publishArguments) != 0)
{
    return 1;
}

var itchTarget = $"{itchPage}:{channel}";
if (isDryRun)
{
    var stepOutputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
    if (!string.IsNullOrEmpty(stepOutputPath))
    {
        File.AppendAllLines(stepOutputPath, [$"folder={publishFolder}", $"target={itchTarget}", $"version={version}"]);
    }

    Console.WriteLine($"Dry run: {publishFolder} would be pushed to {itchTarget} as {version}");
    return 0;
}

Console.WriteLine($"Pushing to {itchTarget}");
var pushArguments = new[] { "push", publishFolder, itchTarget, "--userversion", version, "--if-changed" };
return Start("butler", pushArguments);

static bool TryRun(
    string program,
    string[] arguments,
    out string output)
{
    var startInfo = new ProcessStartInfo(program, arguments)
    {
        RedirectStandardOutput = true
    };
    var process = Process.Start(startInfo)!;
    output = process.StandardOutput.ReadToEnd().Trim();
    process.WaitForExit();
    var exitCode = process.ExitCode;
    process.Dispose();
    if (exitCode != 0)
    {
        Console.Error.WriteLine(output);
        Console.Error.WriteLine($"error: '{program} {string.Join(' ', arguments)}' failed with exit code {exitCode}.");
    }

    return exitCode == 0;
}

static int Start(string program, string[] arguments)
{
    var process = Process.Start(program, arguments);
    process.WaitForExit();
    var exitCode = process.ExitCode;
    process.Dispose();
    return exitCode;
}
