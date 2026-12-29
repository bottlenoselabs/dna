// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class GameListFunctions
{
    private static ReadOnlySpan<byte> ProjectStart => "Games."u8;

    private static ReadOnlySpan<byte> ProjectEnd => ".csproj"u8;

    public static ReadOnlySpan<byte> GetProject(ReadOnlySpan<byte> games, int index)
    {
        while (TryTakeProject(ref games, out var project))
        {
            if (index == 0)
            {
                return project;
            }

            index--;
        }

        return default;
    }

    public static ReadOnlySpan<byte> GetName(ReadOnlySpan<byte> project)
    {
        var name = project[(GetFolder(project).Length + 1)..];
        name = name.StartsWith(ProjectStart) ? name[ProjectStart.Length..] : name;
        return name.EndsWith(ProjectEnd) ? name[..^ProjectEnd.Length] : name;
    }

    public static ReadOnlySpan<byte> GetFolder(ReadOnlySpan<byte> project)
    {
        return project[..project.LastIndexOfAny((byte)'/', (byte)'\\')];
    }

    public static bool TryTakeProject(scoped ref ReadOnlySpan<byte> games, out ReadOnlySpan<byte> project)
    {
        project = default;
        while (project.IsEmpty && !games.IsEmpty)
        {
            var length = games.IndexOf((byte)'\n');
            project = (length < 0 ? games : games[..length]).TrimEnd((byte)'\r');
            games = length < 0 ? default : games[(length + 1)..];
        }

        return !project.IsEmpty;
    }
}
