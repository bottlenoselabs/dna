// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text.Json;
using bottlenoselabs.Tools;

namespace bottlenoselabs.WatchCode;

internal sealed class GameProject
{
    private const string FrameworkProject = "Dna.Framework.App.csproj";

    public required string ProjectPath { get; init; }

    public required IReadOnlyList<string> BuildOptions { get; init; }

    public required IReadOnlyList<string> CodeFolders { get; init; }

    public required IReadOnlyList<string> ReferenceFolders { get; init; }

    public bool HasPlugins { get; init; }

    public required string LibrariesFolder { get; init; }

    public string CodeStatePath => Path.Combine(Path.GetDirectoryName(LibrariesFolder)!, "CodeState.txt");

    public static GameProject? Read(string path, IReadOnlyList<string> options)
    {
        string[] buildOptions = [.. options, "-p:IsZeroCSharp=true"];
        string[] arguments = ["build", path, .. buildOptions, "-getProperty:OutDir,ZeroTargetFolder,IsEnabledGameLibrary", "-getItem:ProjectReference,Plugin"];
        if (!Dotnet.TryRead(arguments, out var output))
        {
            Console.Error.WriteLine(output);
            Console.Error.WriteLine($"watchcode: '{path}' couldn't be read.");
            return null;
        }

        var game = Parse(path, buildOptions, output);
        if (game == null)
        {
            Console.Error.WriteLine($"watchcode: '{path}' has no libraries to build: set IsEnabledGameLibrary in it, or give it a plugin.");
        }

        return game;
    }

    public (string Path, DateTime Time)[] ReadReferences()
    {
        return ReferenceFolders
            .Where(Directory.Exists)
            .SelectMany(static x => Directory.GetFiles(x, "*", SearchOption.AllDirectories))
            .Where(static x => Path.GetExtension(x) is ".cs" or ".csproj")
            .Prepend(ProjectPath)
            .Select(static x => (x, File.GetLastWriteTimeUtc(x)))
            .Order()
            .ToArray();
    }

    public void WriteCodeState(CodeState state)
    {
        FileReplacer.Write(CodeStatePath, state.ToString());
    }

    public void WriteCodeErrors(DateTime time, IEnumerable<CodeError> errors)
    {
        var timeText = time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        var lines = errors.Distinct().Select(x => $"{timeText}\t{x.Source}\t{x.Message}").Prepend(nameof(CodeState.Failed));
        FileReplacer.Write(CodeStatePath, string.Join('\n', lines));
    }

    internal static GameProject? Parse(
        string path,
        IReadOnlyList<string> buildOptions,
        string evaluation)
    {
        using var document = JsonDocument.Parse(evaluation);
        var properties = document.RootElement.GetProperty("Properties");
        var items = document.RootElement.GetProperty("Items");
        var plugins = items.GetProperty("Plugin").EnumerateArray().ToArray();
        if (plugins.Length == 0 && properties.GetProperty("IsEnabledGameLibrary").GetString() != "true")
        {
            return null;
        }

        var references = items.GetProperty("ProjectReference").EnumerateArray()
            .Where(static x => !x.TryGetProperty("OutputItemType", out var type) || type.GetString() != "Analyzer");
        var projects = references.Concat(plugins)
            .Select(static x => Path.GetFullPath(x.GetProperty("FullPath").GetString()!))
            .Distinct()
            .ToArray();
        var watchedProjects = projects
            .Where(static x => Path.GetFileName(x) != FrameworkProject)
            .Prepend(path);
        var outputFolder = properties.GetProperty("OutDir").GetString() + properties.GetProperty("ZeroTargetFolder").GetString();
        return new GameProject
        {
            ProjectPath = path,
            BuildOptions = buildOptions,
            CodeFolders = [.. watchedProjects.Select(static x => Path.GetDirectoryName(x)!).Distinct()],
            ReferenceFolders = [.. projects.Select(GetReferenceFolder)],
            HasPlugins = plugins.Length != 0,
            LibrariesFolder = Path.Combine(Path.GetDirectoryName(path)!, outputFolder, "Plugins")
        };
    }

    private static string GetReferenceFolder(string project)
    {
        var folder = Path.GetDirectoryName(project)!;
        return Path.GetFileName(project) == FrameworkProject ? Path.GetDirectoryName(folder)! : folder;
    }
}
