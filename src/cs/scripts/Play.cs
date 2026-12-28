#!/usr/bin/env dotnet
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

const string Assetyard = "src/cs/production/tools/Assetyard";
const string WorktreeLine = "worktree ";
const string BranchLine = "branch refs/heads/";
const string DefaultGame = "games/ArenaOS";

if (args.Length == 0)
{
    Console.Error.WriteLine($"Usage: dotnet Play.cs <worktree: its folder, its folder's name or its branch> [<game, {DefaultGame} if left out> [<the game's options>]]");
    return 1;
}

var folder = Directory.Exists(args[0]) ? Path.GetFullPath(args[0]) : FindWorktree(args[0]);
if (folder == null)
{
    Console.Error.WriteLine($"No worktree has the folder or the branch '{args[0]}'. 'git worktree list' lists them.");
    return 1;
}

var game = "src/cs/" + (args.Length > 1 ? args[1] : DefaultGame);
if (!Directory.Exists(Path.Combine(folder, game)))
{
    Console.Error.WriteLine($"{folder} has no {game}.");
    return 1;
}

Console.WriteLine($"Playing {game} of {folder}.");
var exitCode = Run(["run", "--project", Assetyard, "--", "cook", game]);
return exitCode == 0 ? Run(["run", "--project", game, "--", .. args.Skip(2)]) : exitCode;

int Run(IEnumerable<string> arguments)
{
    var startInfo = new ProcessStartInfo("dotnet", arguments) { WorkingDirectory = folder };
    using var process = Process.Start(startInfo)!;
    process.WaitForExit();
    return process.ExitCode;
}

static string? FindWorktree(string name)
{
    var scriptFolder = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
    var startInfo = new ProcessStartInfo("git", ["worktree", "list", "--porcelain"])
    {
        WorkingDirectory = scriptFolder,
        RedirectStandardOutput = true
    };
    using var git = Process.Start(startInfo)!;
    var worktree = string.Empty;
    string? found = null;
    while (git.StandardOutput.ReadLine() is { } line)
    {
        if (line.StartsWith(WorktreeLine, StringComparison.Ordinal))
        {
            worktree = line[WorktreeLine.Length..];
        }

        if (line == BranchLine + name || (line.StartsWith(WorktreeLine, StringComparison.Ordinal) && Path.GetFileName(worktree) == name))
        {
            found ??= worktree;
        }
    }

    git.WaitForExit();
    return found;
}
