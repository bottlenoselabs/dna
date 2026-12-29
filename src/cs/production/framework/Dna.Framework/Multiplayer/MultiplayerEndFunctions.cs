// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MultiplayerEndFunctions
{
    public static ReadOnlySpan<byte> GetName(MultiplayerEnd end)
    {
        return end switch
        {
            MultiplayerEnd.Left => "left"u8,
            MultiplayerEnd.NoAnswer => "no answer"u8,
            MultiplayerEnd.LostConnection => "lost connection"u8,
            MultiplayerEnd.OtherVersion => "another version"u8,
            MultiplayerEnd.HostIsFull => "the match is full"u8,
            MultiplayerEnd.Desynced => "desynced"u8,
            MultiplayerEnd.TooSlow => "too slow"u8,
            MultiplayerEnd.WorldTooBig => "the world is too big"u8,
            MultiplayerEnd.WorldUnreadable => "the world couldn't be read"u8,
            _ => "none"u8
        };
    }
}
