#!/usr/bin/env dotnet
#:include GameBuilds.cs
// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;

var interval = 60;
if (args.Length is not (3 or 4) || (args.Length == 4 && !int.TryParse(args[3], CultureInfo.InvariantCulture, out interval)))
{
    Console.Error.WriteLine("Usage: dotnet CompareImages.cs <game, such as games/ArenaOS> <recording> <new folder for the images> [every how many frames]");
    return 1;
}

var imageFolder = Path.GetFullPath(args[2]);
if (Directory.Exists(imageFolder))
{
    Console.Error.WriteLine($"{imageFolder} is there already. Give a new folder.");
    return 1;
}

_ = Directory.CreateDirectory(imageFolder);
var root = GameBuilds.FindRoot();
var builds = new GameBuilds(args[0], root);
var recording = Path.Combine(builds.TempFolder, "recording.txt");
if (!builds.ConvertToText(Path.GetFullPath(args[1]), recording))
{
    return 1;
}

var recordingWithoutState = Path.Combine(builds.TempFolder, "recording-without-state.txt");
File.WriteAllLines(recordingWithoutState, File.ReadLines(recording).Where(line => line.Split(' ').ElementAtOrDefault(1) != "State"));
try
{
    return builds.BuildBranchAndMain() && Replay(builds.Main, "before") && Replay(builds.Branch, "after") && Compare() ? 0 : 1;
}
finally
{
    builds.RemoveMain();
}

bool Replay(string program, string name)
{
    var folder = Path.Combine(imageFolder, name);
    var exitCode = builds.Start(root, name, program, ["--no-window", "--replay-input", recordingWithoutState, "--image-folder", folder, "--image-interval", interval.ToString(CultureInfo.InvariantCulture)]);
    if (exitCode == 0 && Directory.Exists(folder) && Directory.GetFiles(folder).Length != 0)
    {
        return true;
    }

    Console.Error.WriteLine($"The replay for {folder} ended with exit code {exitCode}{(exitCode == 0 ? $", without an image: the recording needs at least {interval} frames, and the game has to be built with a GPU" : string.Empty)}.");
    Console.Error.WriteLine(File.ReadAllText(builds.GetLogPath(name)));
    return false;
}

bool Compare()
{
    var images = Directory.GetFiles(imageFolder, "*.png", SearchOption.AllDirectories);
    var imageNames = images.Select(Path.GetFileName).Distinct().Order(StringComparer.Ordinal);
    foreach (var imageName in imageNames)
    {
        var before = Path.Combine(imageFolder, "before", imageName!);
        var after = Path.Combine(imageFolder, "after", imageName!);
        if (!File.Exists(before) || !File.Exists(after))
        {
            Console.WriteLine($"missing    {(File.Exists(before) ? after : before)}");
            continue;
        }

        var isSame = File.ReadAllBytes(before).AsSpan().SequenceEqual(File.ReadAllBytes(after));
        Console.WriteLine(isSame ? $"same       {after}" : $"different  {before}  {after}");
    }

    return true;
}
