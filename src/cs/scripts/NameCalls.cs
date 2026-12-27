#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

const string VersionStart = "Version ";
const string VersionEnd = ", started at ";
const string SymbolsFolder = "artifacts/symbols";
const string Project = "src/cs/examples/Triangle";

if (args.Length is not (1 or 2))
{
    Console.Error.WriteLine("Usage: dotnet NameCalls.cs <log> [<map>]");
    return 1;
}

var log = Path.GetFullPath(args[0]);
var map = args.Length == 2 ? Path.GetFullPath(args[1]) : FindMap(log);
if (map == null)
{
    return 1;
}

var sdk = new ProcessStartInfo("dotnet", ["msbuild", Project, "-p:IsZeroCSharp=true", "-getProperty:ZeroSdkRoot"])
{
    RedirectStandardOutput = true
};
var sdkProcess = Process.Start(sdk)!;
var sdkFolder = sdkProcess.StandardOutput.ReadToEnd().Trim();
sdkProcess.WaitForExit();
if (sdkProcess.ExitCode != 0)
{
    Console.Error.WriteLine(sdkFolder);
    return 1;
}

var tool = Path.Combine(sdkFolder, "payload", "tools", "zero-bitcode", "zero-bitcode.dll");
var process = Process.Start("dotnet", [tool, "name-trace", map, log]);
process.WaitForExit();
return process.ExitCode;

static string? FindMap(string log)
{
    var firstLine = File.ReadLines(log).FirstOrDefault(string.Empty);
    var versionEnd = firstLine.IndexOf(VersionEnd, StringComparison.Ordinal);
    if (!firstLine.StartsWith(VersionStart, StringComparison.Ordinal) || versionEnd < VersionStart.Length)
    {
        Console.Error.WriteLine($"error: {log} doesn't start with a game's version.");
        return null;
    }

    var version = firstLine[VersionStart.Length..versionEnd];
    var candidates = Directory.Exists(SymbolsFolder) ? Directory.GetFiles(SymbolsFolder, "*.map") : [];
    var maps = candidates.Where(candidate => Path.GetFileName(candidate).Contains($"_{version}_", StringComparison.Ordinal)).ToArray();
    if (maps.Length == 0)
    {
        Console.Error.WriteLine($"error: No map is of version {version}. Put it in {SymbolsFolder}: dotnet publish made it with the game, and the itch.io workflow keeps it in its run.");
        return null;
    }

    if (maps.Length > 1)
    {
        Console.Error.WriteLine($"error: Several maps are of version {version}. Add the one for the log's game and platform:");
        Console.Error.WriteLine(string.Join('\n', maps));
        return null;
    }

    return maps[0];
}
