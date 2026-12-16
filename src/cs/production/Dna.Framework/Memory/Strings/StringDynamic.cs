// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct StringDynamic : IEquatable<StringDynamic>, IUtf8SpanFormattable
{
    public const int DefaultCapacity = 32;

    private readonly MemoryAllocator _allocator;
    private readonly StringDynamicState* _state;

    private StringDynamic(MemoryAllocator allocator, StringDynamicState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Capacity => State.Data.Length;

    public int Length => State.Length;

    public bool IsEmpty => Length == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref StringDynamicState State
    {
        get
        {
            unsafe
            {
                if (Checks.IsEnabled && _state == null)
                {
                    Checks.Fail("A StringDynamic was used before it was made, or after making it failed."u8);
                }

                return ref *_state;
            }
        }
    }

    public static bool operator ==(in StringDynamic left, in StringDynamic right)
    {
        return left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static bool operator !=(in StringDynamic left, in StringDynamic right)
    {
        return !left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static StringDynamic Create(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
    {
        unsafe
        {
            if (capacity < 0)
            {
                Checks.Fail("A StringDynamic was asked for a capacity of {0} bytes at {1}."u8, capacity, callSite);
                return default;
            }

            var header = allocator.Allocate(sizeof(StringDynamicState), MemoryAllocator.DefaultAlignment, callSite);
            if (header.IsEmpty)
            {
                return default;
            }

            var data = allocator.Allocate(Math.Max(capacity, 1), 1, callSite);
            if (data.IsEmpty)
            {
                allocator.Free(header, callSite);
                return default;
            }

            var state = (StringDynamicState*)header.Address;
            state->Header = header;
            state->Data = data;
            state->Length = 0;
            return new StringDynamic(allocator, state);
        }
    }

    public ReadOnlySpan<byte> AsUtf8()
    {
        unsafe
        {
            return new ReadOnlySpan<byte>(State.Data.Address, State.Length);
        }
    }

    public void Clear()
    {
        State.Length = 0;
    }

    public bool Append(ReadOnlySpan<byte> utf8)
    {
        var original = State.Data;
        _ = Reserve(utf8.Length, original);
        var length = StringUtf8.Write(utf8, GetFree(), out var isWhole);
        FreeIfReplaced(original);
        return Advance(length, isWhole);
    }

    public bool Append<T>(T value, ReadOnlySpan<char> format = default)
        where T : IUtf8SpanFormattable
    {
        var original = State.Data;
        var length = StringUtf8.Write(value, format, GetFree(), out var isWhole);
        while (!isWhole && Reserve(Math.Max(Capacity, DefaultCapacity), original))
        {
            length = StringUtf8.Write(value, format, GetFree(), out isWhole);
        }

        FreeIfReplaced(original);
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

    public bool Equals(StringDynamic other)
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
            var header = State.Header;
            _allocator.Free(State.Data);
            _allocator.Free(header);
        }
    }

    private bool Reserve(int count, in MemoryBlock original)
    {
        unsafe
        {
            ref var state = ref State;
            var needed = (long)state.Length + count;
            if (needed <= state.Data.Length)
            {
                return true;
            }

            var capacity = (int)Math.Min(Math.Max(needed, (long)state.Data.Length * 2), int.MaxValue);
            var data = _allocator.Allocate(capacity, 1);
            if (data.IsEmpty)
            {
                return false;
            }

            new ReadOnlySpan<byte>(state.Data.Address, state.Length).CopyTo(data.Bytes);
            if (state.Data.Address != original.Address)
            {
                _allocator.Free(state.Data);
            }

            state.Data = data;
            return true;
        }
    }

    private void FreeIfReplaced(in MemoryBlock original)
    {
        if (State.Data.Address != original.Address)
        {
            _allocator.Free(original);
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
        var original = State.Data;
        _ = Reserve(template.Length, original);
        var length = StringUtf8.Format(GetFree(), template, valueCount, value0, value1, value2, value3, out var isWhole);
        while (!isWhole && Reserve(Math.Max(Capacity, DefaultCapacity), original))
        {
            length = StringUtf8.Format(GetFree(), template, valueCount, value0, value1, value2, value3, out isWhole);
        }

        FreeIfReplaced(original);
        return Advance(length, isWhole);
    }

    private Span<byte> GetFree()
    {
        unsafe
        {
            return new Span<byte>(State.Data.Address + State.Length, State.Data.Length - State.Length);
        }
    }

    private bool Advance(int length, bool isWhole)
    {
        State.Length += length;
        if (!isWhole && Checks.IsEnabled)
        {
            Checks.Fail("A StringDynamic of {0} bytes couldn't grow, as its allocator had no more memory, so the end of what was added to it is left out."u8, Capacity);
        }

        return isWhole;
    }
}
