// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class LastMap
{
    private const int MaximumNameLength = 16;

    private static ReadOnlySpan<byte> Path => "last-map.txt"u8;

    private static ReadOnlySpan<byte> Towers => "Towers"u8;

    private static bool IsKept => Game.HasWindow && !Game.IsRecordingOrReplaying;

    public static MapName Read()
    {
        if (!IsKept || Game.IsSafeMode || !Files.Exists(FileFolder.PlayerData, Path))
        {
            return MapName.Hills;
        }

        Span<byte> name = stackalloc byte[MaximumNameLength];
        var file = Files.Open(FileFolder.PlayerData, Path);
        var read = file.Read(name, 0);
        file.Close();
        return read.TryGetValue(out var length) && name[..length].SequenceEqual(Towers) ? MapName.Towers : MapName.Hills;
    }

    public static void Write(MapName mapName)
    {
        if (!IsKept)
        {
            return;
        }

        var name = mapName == MapName.Towers ? Towers : "Hills"u8;
        var replaced = Files.Replace(FileFolder.PlayerData, Path, name);
        if (replaced.IsError)
        {
            Log.Warning("The next game won't start in this map: {0}"u8, replaced.Error);
        }
    }
}
