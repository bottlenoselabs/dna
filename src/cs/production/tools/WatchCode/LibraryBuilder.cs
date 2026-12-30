// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Globalization;

namespace bottlenoselabs.WatchCode;

internal sealed class LibraryBuilder(GameProject game, DotnetCommand runDotnet)
{
    private (string Path, DateTime Time)[] _builtReferences = [];

    public string Build()
    {
        game.WriteCodeState(CodeState.Building);
        var before = ReadBuilds(game.LibrariesFolder);
        var time = Stopwatch.StartNew();
        var references = game.ReadReferences();
        string[] gameOnlyOptions = ["--no-restore", "-p:BuildProjectReferences=false"];
        if (game.HasPlugins || !references.SequenceEqual(_builtReferences))
        {
            gameOnlyOptions = [];
            _builtReferences = [];
        }

        string[] arguments = ["build", game.ProjectPath, .. game.BuildOptions, .. gameOnlyOptions, "-t:BuildPlugins", "--nologo", "--verbosity", "quiet", "-terminalLogger:off"];
        if (!runDotnet(arguments, out var output))
        {
            var errors = ReadErrors(output);
            game.WriteCodeErrors(DateTime.Now, errors.Select(CodeError.Parse));
            Console.Error.WriteLine(string.Join(Environment.NewLine, errors));
            return "The code didn't build, so the game keeps what it has.";
        }

        _builtReferences = references;
        var changed = GetChanged(before, ReadBuilds(game.LibrariesFolder));
        game.WriteCodeState(changed.Length == 0 ? CodeState.Unchanged : CodeState.Ready);
        return Describe(changed, time.Elapsed);
    }

    internal static string[] ReadErrors(string output)
    {
        var errors = output
            .Split('\n', StringSplitOptions.TrimEntries)
            .Where(static x => x.Contains(": error ", StringComparison.Ordinal))
            .Distinct()
            .ToArray();
        return errors.Length == 0 ? [output] : errors;
    }

    internal static string[] GetChanged(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after)
    {
        return after
            .Where(x => !before.TryGetValue(x.Key, out var build) || build != x.Value)
            .Select(static x => x.Key)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    internal static string Describe(string[] changed, TimeSpan time)
    {
        return changed.Length == 0
            ? "Nothing changed in the game's libraries. After a change to what the game runs itself, such as a system's constructor, build the whole game."
            : string.Create(CultureInfo.InvariantCulture, $"Built {string.Join(" and ", changed)} in {time.TotalSeconds:0.0}s.");
    }

    internal static IReadOnlyDictionary<string, string> ReadBuilds(string folder)
    {
        return Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.txt").ToDictionary(static x => Path.GetFileNameWithoutExtension(x), File.ReadAllText)
            : [];
    }
}
