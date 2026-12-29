// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct StringBuilder
{
    private readonly MemoryStackArray* _bytes;
    private readonly uint _generation;

    internal StringBuilder(MemoryStackArray* bytes)
    {
        _bytes = bytes;
        unsafe
        {
            _generation = bytes->Generation;
        }
    }

    public int Length => AsUtf8().Length;

    public bool IsEmpty => Length == 0;

    public bool IsAlive => ArrayFunctions.IsAlive(_bytes, _generation);

    public static implicit operator StringSpan(in StringBuilder value)
    {
        return value.ToStringSpan();
    }

    [UnscopedRef]
    public StringSpan ToStringSpan()
    {
        return new StringSpan(AsUtf8());
    }

    [UnscopedRef]
    public ReadOnlySpan<byte> AsUtf8()
    {
        if (!CheckUsable())
        {
            return default;
        }

        unsafe
        {
            return new ReadOnlySpan<byte>(_bytes + 1, _bytes->Count);
        }
    }

    public bool Append(StringSpan text)
    {
        if (!CheckOnTop() || (text.Length > GetFree().Length && !Grow(text.Length)))
        {
            return false;
        }

        var length = Utf8.Write(text.AsUtf8(), GetFree(), out _);
        Advance(length);
        return true;
    }

    public bool Append(in StringFormatValue value, StringSpan format = default)
    {
        if (!CheckOnTop())
        {
            return false;
        }

        var length = value.Write(GetFree(), format.AsUtf8(), out var isWhole);
        while (!isWhole)
        {
            if (!Grow(GetFree().Length + 1L))
            {
                return false;
            }

            length = value.Write(GetFree(), format.AsUtf8(), out isWhole);
        }

        Advance(length);
        return true;
    }

    [EndsRef]
    public void Destroy()
    {
        if (_bytes == null || (!Checks.IsEnabled && !IsAlive) || !CheckUsable())
        {
            return;
        }

        if (!MemoryStackFunctions.RemoveArray(_bytes))
        {
            Checks.Fail("A StringBuilder was destroyed before what is above it on its MemoryStack."u8);
        }
    }

    private bool CheckUsable()
    {
        if (!Checks.IsEnabled || IsAlive)
        {
            return true;
        }

        Checks.Fail("A StringBuilder was used before it was made, after making it failed, or after it was destroyed."u8);
        return false;
    }

    private bool CheckOnTop()
    {
        if (!CheckUsable())
        {
            return false;
        }

        if (!Checks.IsEnabled || MemoryStackFunctions.IsOnTop(_bytes))
        {
            return true;
        }

        Checks.Fail("A StringBuilder was added to while something was above it on its MemoryStack: destroy that first."u8);
        return false;
    }

    private Span<byte> GetFree()
    {
        unsafe
        {
            return new Span<byte>(_bytes->Limit, MemoryStackFunctions.GetRoomBytes(_bytes));
        }
    }

    private bool Grow(long addedBytes)
    {
        unsafe
        {
            var length = _bytes->Count + addedBytes;
            var end = _bytes->Limit;
            if (MemoryStackFunctions.GrowArray(_bytes, length))
            {
                _bytes->Limit = end;
                return true;
            }

            if (Checks.IsEnabled)
            {
                Checks.Fail("A StringBuilder couldn't grow to {0} bytes: its MemoryStack holds at most {1} bytes, as MemoryOptions.MaximumStackBytes says, and the computer needs to have memory left."u8, length, MemoryStackFunctions.MaximumBytes);
            }
        }

        return false;
    }

    private void Advance(int length)
    {
        unsafe
        {
            _bytes->Count += length;
            _bytes->Limit += length;
        }
    }
}
