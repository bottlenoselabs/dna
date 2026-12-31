// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    internal const int MaximumIdDepth = 32;

    private const uint FirstHash = 2166136261;
    private const uint HashPrime = 16777619;

    public static void PushId(StringSpan utf8)
    {
        PushHash(GetId(utf8));
    }

    public static void PushId(int number)
    {
        PushHash(GetId(number));
    }

    public static void PopId()
    {
        ref var state = ref State;
        if (state.Ids.Count <= 1)
        {
            Checks.Fail("Ui.PopId was called more times than Ui.PushId."u8);
            return;
        }

        state.Ids.RemoveAt(state.Ids.Count - 1);
    }

    public static uint GetId(StringSpan utf8)
    {
        ref var state = ref State;
        return Hash(state.Ids.IsEmpty ? FirstHash : state.Ids[^1], utf8.AsUtf8());
    }

    public static uint GetId(int number)
    {
        ref var state = ref State;
        return HashNumber(state.Ids.IsEmpty ? FirstHash : state.Ids[^1], number);
    }

    internal static uint GetIdIn(uint parentId, StringSpan utf8)
    {
        return Hash(parentId == 0 ? FirstHash : parentId, utf8.AsUtf8());
    }

    internal static uint GetIdIn(uint parentId, int number)
    {
        return HashNumber(parentId == 0 ? FirstHash : parentId, number);
    }

    private static uint HashNumber(uint hash, int number)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, number);
        return Hash(hash, bytes);
    }

    private static uint Hash(uint hash, ReadOnlySpan<byte> utf8)
    {
        foreach (var value in utf8)
        {
            hash = (hash ^ value) * HashPrime;
        }

        return hash == 0 ? 1 : hash;
    }

    public static uint GetWindowId(StringSpan title)
    {
        return Hash(FirstHash, title.AsUtf8());
    }

    public static uint GetPartId(uint id, byte part)
    {
        var hash = (id ^ part) * HashPrime;
        return hash == 0 ? 1 : hash;
    }

    public static void PushHash(uint id)
    {
        if (!State.Ids.Add(id))
        {
            Checks.Fail("Ui.PushId was called {0} times without Ui.PopId, more than it can hold."u8, MaximumIdDepth);
        }
    }

    public static StringSpan GetLabel(StringSpan utf8)
    {
        var bytes = utf8.AsUtf8();
        var hidden = bytes.IndexOf("##"u8);
        return hidden < 0 ? utf8 : bytes[..hidden];
    }
}
