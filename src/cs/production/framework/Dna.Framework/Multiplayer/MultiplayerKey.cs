// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct MultiplayerKey
{
    private const ulong MessageEnd = 16ul << 56;

    public ulong First;
    public ulong Second;

    public static bool TryCreate(out MultiplayerKey key)
    {
        key = default;
        Span<byte> bytes = stackalloc byte[2 * sizeof(ulong)];
        if (!Process.TryGetRandom(bytes))
        {
            return false;
        }

        var reader = new BytesReader(bytes);
        key.First = reader.Read<ulong>();
        key.Second = reader.Read<ulong>();
        return true;
    }

    public readonly ulong GetHash(ulong firstWord, ulong secondWord)
    {
        var a = First ^ 0x736F6D6570736575;
        var b = Second ^ 0x646F72616E646F6D;
        var c = First ^ 0x6C7967656E657261;
        var d = Second ^ 0x7465646279746573;
        Add(firstWord, ref a, ref b, ref c, ref d);
        Add(secondWord, ref a, ref b, ref c, ref d);
        Add(MessageEnd, ref a, ref b, ref c, ref d);
        c ^= 0xFF;
        for (var round = 0; round < 4; round++)
        {
            Mix(ref a, ref b, ref c, ref d);
        }

        return a ^ b ^ c ^ d;
    }

    private static void Add(
        ulong word,
        ref ulong a,
        ref ulong b,
        ref ulong c,
        ref ulong d)
    {
        d ^= word;
        Mix(ref a, ref b, ref c, ref d);
        Mix(ref a, ref b, ref c, ref d);
        a ^= word;
    }

    private static void Mix(
        ref ulong a,
        ref ulong b,
        ref ulong c,
        ref ulong d)
    {
        a += b;
        b = BitOperations.RotateLeft(b, 13) ^ a;
        a = BitOperations.RotateLeft(a, 32);
        c += d;
        d = BitOperations.RotateLeft(d, 16) ^ c;
        a += d;
        d = BitOperations.RotateLeft(d, 21) ^ a;
        c += b;
        b = BitOperations.RotateLeft(b, 17) ^ c;
        c = BitOperations.RotateLeft(c, 32);
    }
}
