// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct StringFixed : IEquatable<StringFixed>
{
    private readonly MemoryAllocator _allocator;
    private readonly StringFixedState* _state;

    private StringFixed(MemoryAllocator allocator, StringFixedState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Capacity => State.Block.Length - sizeof(StringFixedState);

    public int Length => State.Length;

    public bool IsEmpty => Length == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref StringFixedState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A StringFixed was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    private Span<byte> Bytes => State.Block.Bytes[sizeof(StringFixedState)..];

    public static implicit operator StringFormatValue(StringFixed value)
    {
        return value.ToStringFormatValue();
    }

    public static bool operator ==(in StringFixed left, in StringFixed right)
    {
        return left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static bool operator !=(in StringFixed left, in StringFixed right)
    {
        return !left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static StringFixed Create(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
    {
        if (capacity < 0 || capacity > int.MaxValue - sizeof(StringFixedState))
        {
            Checks.Fail("A StringFixed was asked for a capacity of {0} bytes at {1}."u8, capacity, callSite);
            return default;
        }

        var block = allocator.Allocate(capacity + sizeof(StringFixedState), MemoryAllocator.DefaultAlignment, callSite);
        if (block.IsEmpty)
        {
            return default;
        }

        ref var state = ref block.GetRef<StringFixedState>(0);
        state.Block = block;
        state.Length = 0;
        return new StringFixed(allocator, (StringFixedState*)block.Address);
    }

    public ReadOnlySpan<byte> AsUtf8()
    {
        return Bytes[..State.Length];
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

    public bool Append(ReadOnlySpan<byte> utf8)
    {
        var length = Utf8.Write(utf8, GetFree(), out var isWhole);
        return Advance(length, isWhole);
    }

    public bool Append(in StringFormatValue value, ReadOnlySpan<byte> format = default)
    {
        var length = value.Write(GetFree(), format, out var isWhole);
        return Advance(length, isWhole);
    }

    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        return AppendFormat(template, 1, value0, default(StringFormatValue), default(StringFormatValue), default(StringFormatValue));
    }

    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        return AppendFormat(template, 2, value0, value1, default(StringFormatValue), default(StringFormatValue));
    }

    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        return AppendFormat(template, 3, value0, value1, value2, default(StringFormatValue));
    }

    public bool AppendFormat(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        return AppendFormat(template, 4, value0, value1, value2, value3);
    }

    [EndsRef]
    public bool Insert(int index, ReadOnlySpan<byte> utf8)
    {
        ref var state = ref State;
        if (index < 0 || index > state.Length)
        {
            Checks.Fail("A StringFixed of {0} bytes was asked to insert at byte {1}."u8, state.Length, index);
            return false;
        }

        if (utf8.Length > Capacity - state.Length)
        {
            Checks.Fail("A StringFixed of {0} bytes is full, so what was inserted into it is left out."u8, Capacity);
            return false;
        }

        var bytes = Bytes;
        bytes[index..state.Length].CopyTo(bytes[(index + utf8.Length)..]);
        utf8.CopyTo(bytes[index..]);
        state.Length += utf8.Length;
        return true;
    }

    [EndsRef]
    public void Remove(int index, int length)
    {
        ref var state = ref State;
        if (index < 0 || length < 0 || index + length > state.Length)
        {
            Checks.Fail("A StringFixed of {0} bytes was asked to remove {1} bytes at byte {2}."u8, state.Length, length, index);
            return;
        }

        var bytes = Bytes;
        bytes[(index + length)..state.Length].CopyTo(bytes[index..]);
        state.Length -= length;
    }

    public bool Equals(StringFixed other)
    {
        return AsUtf8().SequenceEqual(other.AsUtf8());
    }

    [EndsRef]
    public void Destroy()
    {
        if (IsAlive)
        {
            var block = State.Block;
            _allocator.Free(block);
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
        var length = Strings.Format(GetFree(), template, valueCount, value0, value1, value2, value3, out var isWhole);
        return Advance(length, isWhole);
    }

    private Span<byte> GetFree()
    {
        return Bytes[State.Length..];
    }

    private bool Advance(int length, bool isWhole)
    {
        State.Length += length;
        if (!isWhole && Checks.IsEnabled)
        {
            Checks.Fail("A StringFixed of {0} bytes is full, so the end of what was added to it is left out."u8, Capacity);
        }

        return isWhole;
    }
}
