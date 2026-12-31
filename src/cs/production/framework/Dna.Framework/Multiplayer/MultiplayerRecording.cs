// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class MultiplayerRecording
{
    public const int KeyBytes = 2 * sizeof(ulong);

    public static void Record(in MultiplayerKey key, in MultiplayerRules rules)
    {
        if (!Multiplayer.Recording.IsAlive)
        {
            return;
        }

        Span<byte> bytes = stackalloc byte[InputRecording.MatchBytes];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes, key.First);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[sizeof(ulong)..], key.Second);
        rules.Version[..].CopyTo(bytes[KeyBytes..]);
        Multiplayer.Recording.WriteMatch(bytes);
        Multiplayer.Recording.Flush();
    }

    public static bool TryReplay(out MultiplayerKey key, ref MultiplayerRules rules)
    {
        key = default;
        Span<byte> bytes = stackalloc byte[InputRecording.MatchBytes];
        if (!Multiplayer.MatchReplay.TryReadMatch(bytes))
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
