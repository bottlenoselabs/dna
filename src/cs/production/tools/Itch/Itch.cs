#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

const string BrowserOption = "--browser";
const string DryRunOption = "--dry-run";

var options = args.Skip(2).ToArray();
if (args.Length < 2 || options.Except([BrowserOption, DryRunOption]).Any())
{
    Console.Error.WriteLine($"Usage: dotnet Itch.cs <game folder> <itch.io page, such as user/game> [{BrowserOption}] [{DryRunOption}]");
    return 1;
}

var gameFolder = Path.GetFullPath(args[0]);
var itchPage = args[1];
var isForBrowser = options.Contains(BrowserOption);
var hasMap = !isForBrowser && !OperatingSystem.IsLinux();
var isDryRun = options.Contains(DryRunOption);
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

var platform = isForBrowser ? "browser" : RuntimeInformation.RuntimeIdentifier;
var channel = platform.Replace("win-", "windows-", StringComparison.Ordinal);
var publishFolder = Path.Combine(repositoryFolder, "artifacts", "itch", Path.GetFileName(gameFolder), platform);
if (Directory.Exists(publishFolder))
{
    Directory.Delete(publishFolder, true);
}

Console.WriteLine($"Publishing {Path.GetFileName(gameFolder)} {version} for {platform}");
string[] mapArguments = hasMap ? ["-p:StackTraceSupport=true"] : [];
string[] publishArguments = ["publish", project, "-c", "Release", isForBrowser ? "-p:ZeroTarget=wasm" : "-p:IsEnabledPlatformPackaging=true", .. mapArguments, "-o", publishFolder];
if (Start("dotnet", publishArguments) != 0)
{
    return 1;
}

var symbolsFolder = Path.Combine(repositoryFolder, "artifacts", "symbols");
if (hasMap && changes.Length == 0)
{
    var projectName = Path.GetFileNameWithoutExtension(project);
    var map = Path.Combine(repositoryFolder, "artifacts", "zero-cs", "bin", projectName, "release", projectName + ".map");
    Directory.CreateDirectory(symbolsFolder);
    File.Copy(map, Path.Combine(symbolsFolder, $"{Path.GetFileName(gameFolder)}_{version}_{platform}.map"), true);
}

var itchTarget = $"{itchPage}:{channel}";
if (isDryRun)
{
    var stepOutputPath = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
    if (!string.IsNullOrEmpty(stepOutputPath))
    {
        File.AppendAllLines(stepOutputPath, [$"folder={publishFolder}", $"channel={channel}", $"version={version}", $"symbols={symbolsFolder}"]);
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
