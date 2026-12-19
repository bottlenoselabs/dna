// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MaximumIdDepth = 32;
    private const uint FirstHash = 2166136261;
    private const uint HashPrime = 16777619;

    private static ArrayFixed<uint> _ids;

    public static void PushId(ReadOnlySpan<byte> utf8)
    {
        PushHash(GetId(utf8));
    }

    public static void PushId(int number)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)(number >> (i * 8));
        }

        PushHash(GetId(bytes));
    }

    public static void PopId()
    {
        if (_ids.Count <= 1)
        {
            Checks.Fail("Ui.PopId was called more times than Ui.PushId."u8);
            return;
        }

        _ids.RemoveAt(_ids.Count - 1);
    }

    private static uint GetId(ReadOnlySpan<byte> utf8)
    {
        var hash = _ids.IsEmpty ? FirstHash : _ids[^1];
        foreach (var value in utf8)
        {
            hash = (hash ^ value) * HashPrime;
        }

        return hash == 0 ? 1 : hash;
    }

    private static void PushHash(uint id)
    {
        if (!_ids.Add(id))
        {
            Checks.Fail("Ui.PushId was called {0} times without Ui.PopId, more than it can hold."u8, MaximumIdDepth);
        }
    }

    private static ReadOnlySpan<byte> GetLabel(ReadOnlySpan<byte> utf8)
    {
        var hidden = utf8.IndexOf("##"u8);
        return hidden < 0 ? utf8 : utf8[..hidden];
    }
}
