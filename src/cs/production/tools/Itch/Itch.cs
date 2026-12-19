#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

if (args.Length == 0 || args.Length > 2 || (args.Length == 2 && args[1] != "--dry-run"))
{
    Console.Error.WriteLine("Usage: dotnet Itch.cs <game folder> [--dry-run]");
    return 1;
}

var gameFolder = Path.GetFullPath(args[0]);
var isDryRun = args.Length == 2;
var projects = Directory.GetFiles(gameFolder, "*.csproj");
if (projects.Length != 1)
{
    Console.Error.WriteLine($"error: {gameFolder} should have one project file, and it has {projects.Length}.");
    return 1;
}

var project = projects[0];
var itchProject = Run("dotnet", ["msbuild", project, "-getProperty:ItchProject"]).Trim();
if (itchProject.Length == 0)
{
    Console.Error.WriteLine($"error: {project} has no ItchProject, such as <ItchProject>user/game</ItchProject>.");
    return 1;
}

var changes = Run("git", ["status", "--porcelain"]);
if (!isDryRun && changes.Length != 0)
{
    Console.Error.WriteLine("error: Commit or remove the changes first, so the build is the commit it says it is:");
    Console.Error.Write(changes);
    return 1;
}

var commitDate = Run("git", ["log", "-1", "--format=%cd", "--date=format:%Y.%m.%d"]).Trim();
var commitHash = Run("git", ["log", "-1", "--format=%H"]).Trim();
var version = $"{commitDate}-{commitHash[..8]}";
var runtimeIdentifier = RuntimeInformation.RuntimeIdentifier;
var channel = runtimeIdentifier.Replace("win-", "windows-", StringComparison.Ordinal);
var repositoryFolder = Run("git", ["rev-parse", "--show-toplevel"]).Trim();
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

var itchTarget = $"{itchProject}:{channel}";
if (isDryRun)
{
    Console.WriteLine($"Dry run: {publishFolder} would be pushed to {itchTarget} as {version}");
    return 0;
}

Console.WriteLine($"Pushing to {itchTarget}");
var pushArguments = new[] { "push", publishFolder, itchTarget, "--userversion", version, "--if-changed" };
return Start("butler", pushArguments);

static string Run(string program, string[] arguments)
{
    var startInfo = new ProcessStartInfo(program, arguments)
    {
        RedirectStandardOutput = true
    };
    var process = Process.Start(startInfo)!;
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    process.Dispose();
    return output;
}

static int Start(string program, string[] arguments)
{
    var process = Process.Start(program, arguments);
    process.WaitForExit();
    var exitCode = process.ExitCode;
    process.Dispose();
    return exitCode;
}
