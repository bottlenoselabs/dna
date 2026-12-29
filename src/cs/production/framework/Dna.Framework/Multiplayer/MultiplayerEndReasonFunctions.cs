// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MultiplayerEndReasonFunctions
{
    public static ReadOnlySpan<byte> GetName(MultiplayerEndReason end)
    {
        return end switch
        {
            MultiplayerEndReason.Left => "left"u8,
            MultiplayerEndReason.NoAnswer => "no answer"u8,
            MultiplayerEndReason.LostConnection => "lost connection"u8,
            MultiplayerEndReason.OtherVersion => "another version"u8,
            MultiplayerEndReason.HostIsFull => "the match is full"u8,
            MultiplayerEndReason.Desynced => "desynced"u8,
            MultiplayerEndReason.TooSlow => "too slow"u8,
            MultiplayerEndReason.WorldTooBig => "the world is too big"u8,
            MultiplayerEndReason.WorldUnreadable => "the world couldn't be read"u8,
            _ => "none"u8
        };
    }
}
