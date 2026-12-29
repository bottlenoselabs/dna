// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class MultiplayerRecording
{
    public const int MatchBytes = KeyBytes + MultiplayerRules.VersionBytes;

    private const int KeyBytes = 2 * sizeof(ulong);

    public static void Record(in MultiplayerKey key, in MultiplayerRules rules)
    {
        if (!Game.Recording.IsAlive)
        {
            return;
        }

        Span<byte> bytes = stackalloc byte[MatchBytes];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, key.First);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[sizeof(ulong)..], key.Second);
        rules.Version[..].CopyTo(bytes[KeyBytes..]);
        Game.KeepRecording(Game.Recording.WriteMatch(bytes));
    }

    public static bool TryReplay(out MultiplayerKey key, ref MultiplayerRules rules)
    {
        key = default;
        Span<byte> bytes = stackalloc byte[MatchBytes];
        if (!Game.MatchReplay.TryReadMatch(bytes))
        {
            return false;
        }

        var reader = new BytesReader(bytes);
        key.First = reader.Read<ulong>();
        key.Second = reader.Read<ulong>();
        reader.Rest.CopyTo(rules.Version[..]);
        return true;
    }
}
