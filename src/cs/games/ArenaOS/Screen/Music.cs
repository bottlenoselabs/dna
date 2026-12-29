// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Music
{
    public static void Play(bool isInMatch)
    {
        var played = Audio.PlayMusic(isInMatch ? "music/match.music"u8 : "music/menu.music"u8);
        if (played.IsError)
        {
            Log.Error("The game has no music: {0}"u8, played.Error);
        }
    }
}
