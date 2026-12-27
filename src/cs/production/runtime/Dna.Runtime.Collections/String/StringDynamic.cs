// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct StringDynamic : IEquatable<StringDynamic>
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
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A StringDynamic was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    public static implicit operator StringFormatValue(StringDynamic value)
    {
        return value.ToStringFormatValue();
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

        ref var state = ref header.GetRef<StringDynamicState>(0);
        state.Header = header;
        state.Data = data;
        state.Length = 0;
        return new StringDynamic(allocator, (StringDynamicState*)header.Address);
    }

    public ReadOnlySpan<byte> AsUtf8()
    {
        return State.Data.Bytes[..State.Length];
    }

    public StringFormatValue ToStringFormatValue()
    {
        return new StringFormatValue(AsUtf8());
    }

    [EndsRef]
    public void Clear()
    {
        State.Length = 0;
    }

    [EndsRef]
    public bool Append(ReadOnlySpan<byte> utf8)
    {
        var original = State.Data;
        _ = Reserve(utf8.Length, original);
        var length = Utf8.Write(utf8, GetFree(), out var isWhole);
        FreeIfReplaced(original);
        return Advance(length, isWhole);
    }

    [EndsRef]
    public bool Append(in StringFormatValue value, ReadOnlySpan<byte> format = default)
    {
        var original = State.Data;
        var length = value.Write(GetFree(), format, out var isWhole);
        while (!isWhole && Reserve(Math.Max(Capacity - Length + 1, DefaultCapacity), original))
        {
            length = value.Write(GetFree(), format, out isWhole);
        }

        FreeIfReplaced(original);
        return Advance(length, isWhole);
    }

    [EndsRef]
    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        return AppendFormat(template, 1, value0, default(StringFormatValue), default(StringFormatValue), default(StringFormatValue));
    }

    [EndsRef]
    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        return AppendFormat(template, 2, value0, value1, default(StringFormatValue), default(StringFormatValue));
    }

    [EndsRef]
    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        return AppendFormat(template, 3, value0, value1, value2, default(StringFormatValue));
    }

    [EndsRef]
    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        return AppendFormat(template, 4, value0, value1, value2, value3);
    }

    public bool Equals(StringDynamic other)
    {
        return AsUtf8().SequenceEqual(other.AsUtf8());
    }

    [EndsRef]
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

        state.Data.Bytes[..state.Length].CopyTo(data.Bytes);
        if (state.Data.Address != original.Address)
        {
            _allocator.Free(state.Data);
        }

        state.Data = data;
        return true;
    }

    private void FreeIfReplaced(in MemoryBlock original)
    {
        if (State.Data.Address != original.Address)
        {
            _allocator.Free(original);
        }
    }

    private bool AppendFormat(
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        var original = State.Data;
        _ = Reserve(template.Length, original);
        var length = Strings.Format(GetFree(), template, valueCount, value0, value1, value2, value3, out var isWhole);
        while (!isWhole && Reserve(Math.Max(Capacity - Length + 1, DefaultCapacity), original))
        {
            length = Strings.Format(GetFree(), template, valueCount, value0, value1, value2, value3, out isWhole);
        }

        FreeIfReplaced(original);
        return Advance(length, isWhole);
    }

    private Span<byte> GetFree()
    {
        return State.Data.Bytes[State.Length..];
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
