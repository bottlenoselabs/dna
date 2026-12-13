// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly unsafe struct StringFixedSize : IEquatable<StringFixedSize>, IUtf8SpanFormattable
{
    private readonly MemoryAllocator _allocator;
    private readonly StringFixedSizeState* _state;

    private StringFixedSize(MemoryAllocator allocator, StringFixedSizeState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Capacity => State.Block.Length - sizeof(StringFixedSizeState);

    public int Length => State.Length;

    public bool IsEmpty => Length == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref StringFixedSizeState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A StringFixedSize was used before it was made, or after making it failed."u8);
            }

            return ref *_state;
        }
    }

    private byte* Bytes => State.Block.Address + sizeof(StringFixedSizeState);

    public static bool operator ==(in StringFixedSize left, in StringFixedSize right)
    {
        return left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static bool operator !=(in StringFixedSize left, in StringFixedSize right)
    {
        return !left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static StringFixedSize Create(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
    {
        if (capacity < 0 || capacity > int.MaxValue - sizeof(StringFixedSizeState))
        {
            Checks.Fail("A StringFixedSize was asked for a capacity of {0} bytes at {1}."u8, capacity, callSite);
            return default;
        }

        var block = allocator.Allocate(capacity + sizeof(StringFixedSizeState), MemoryAllocator.DefaultAlignment, callSite);
        if (block.IsEmpty)
        {
            return default;
        }

        var state = (StringFixedSizeState*)block.Address;
        state->Block = block;
        state->Length = 0;
        return new StringFixedSize(allocator, state);
    }

    public ReadOnlySpan<byte> AsUtf8()
    {
        return new ReadOnlySpan<byte>(Bytes, State.Length);
    }

    public void Clear()
    {
        State.Length = 0;
    }

    public bool Append(ReadOnlySpan<byte> utf8)
    {
        var length = StringUtf8.Write(utf8, GetFree(), out var isWhole);
        return Advance(length, isWhole);
    }

    public bool Append<T>(T value, ReadOnlySpan<char> format = default)
        where T : IUtf8SpanFormattable
    {
        var length = StringUtf8.Write(value, format, GetFree(), out var isWhole);
        return Advance(length, isWhole);
    }

    public bool AppendFormat<T0>(
        ReadOnlySpan<byte> template,
        T0 value0)
        where T0 : IUtf8SpanFormattable
    {
        return AppendFormat(template, 1, value0, default(StringNoValue), default(StringNoValue), default(StringNoValue));
    }

    public bool AppendFormat<T0, T1>(
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1)
        where T0 : IUtf8SpanFormattable
        where T1 : IUtf8SpanFormattable
    {
        return AppendFormat(template, 2, value0, value1, default(StringNoValue), default(StringNoValue));
    }

    public bool AppendFormat<T0, T1, T2>(
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2)
        where T0 : IUtf8SpanFormattable
        where T1 : IUtf8SpanFormattable
        where T2 : IUtf8SpanFormattable
    {
        return AppendFormat(template, 3, value0, value1, value2, default(StringNoValue));
    }

    public bool AppendFormat<T0, T1, T2, T3>(
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2,
        T3 value3)
        where T0 : IUtf8SpanFormattable
        where T1 : IUtf8SpanFormattable
        where T2 : IUtf8SpanFormattable
        where T3 : IUtf8SpanFormattable
    {
        return AppendFormat(template, 4, value0, value1, value2, value3);
    }

    public bool Equals(StringFixedSize other)
    {
        return AsUtf8().SequenceEqual(other.AsUtf8());
    }

    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        return StringUtf8.TryFormat(AsUtf8(), destination, out charsWritten);
    }

    public bool TryFormat(
        Span<byte> utf8Destination,
        out int bytesWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        return StringUtf8.TryFormat(AsUtf8(), utf8Destination, out bytesWritten);
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            var block = State.Block;
            _allocator.Free(block);
        }
    }

    private bool AppendFormat<T0, T1, T2, T3>(
        ReadOnlySpan<byte> template,
        int valueCount,
        T0 value0,
        T1 value1,
        T2 value2,
        T3 value3)
        where T0 : IUtf8SpanFormattable
        where T1 : IUtf8SpanFormattable
        where T2 : IUtf8SpanFormattable
        where T3 : IUtf8SpanFormattable
    {
        var length = StringUtf8.Format(GetFree(), template, valueCount, value0, value1, value2, value3, out var isWhole);
        return Advance(length, isWhole);
    }

    private Span<byte> GetFree()
    {
        return new Span<byte>(Bytes + State.Length, Capacity - State.Length);
    }

    private bool Advance(int length, bool isWhole)
    {
        State.Length += length;
        if (!isWhole && Checks.IsEnabled)
        {
            Checks.Fail("A StringFixedSize of {0} bytes is full, so the end of what was added to it is left out."u8, Capacity);
        }

        return isWhole;
    }
}
