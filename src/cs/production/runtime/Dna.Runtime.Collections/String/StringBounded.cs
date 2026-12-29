// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public readonly struct StringBounded : IEquatable<StringBounded>
{
    private readonly ArrayBounded<byte> _bytes;

    internal StringBounded(ArrayBounded<byte> bytes)
    {
        _bytes = bytes;
    }

    public int Capacity => _bytes.Capacity;

    public int Length => _bytes.Count;

    public bool IsEmpty => Length == 0;

    public bool IsAlive => _bytes.IsAlive;

    public static implicit operator StringSpan(in StringBounded value)
    {
        return value.ToStringSpan();
    }

    public static implicit operator StringFormatValue(in StringBounded value)
    {
        return value.ToStringFormatValue();
    }

    public static bool operator ==(in StringBounded left, in StringBounded right)
    {
        return left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static bool operator !=(in StringBounded left, in StringBounded right)
    {
        return !left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    public static StringBounded Create(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
    {
        if (!CheckCapacity(capacity, callSite))
        {
            return default;
        }

        var bytes = ArrayBounded.Create<byte>(allocator, capacity, callSite);
        return bytes.IsAlive ? new StringBounded(bytes) : default;
    }

    [UnscopedRef]
    public StringSpan ToStringSpan()
    {
        return new StringSpan(AsUtf8());
    }

    [UnscopedRef]
    public ReadOnlySpan<byte> AsUtf8()
    {
        return _bytes.CheckUsable() ? _bytes.GetMemory()[.._bytes.Count] : default;
    }

    [UnscopedRef]
    public StringFormatValue ToStringFormatValue()
    {
        return new StringFormatValue(AsUtf8());
    }

    [EndsRef]
    public void Clear()
    {
        _bytes.Clear();
    }

    public bool Append(StringSpan text)
    {
        if (!_bytes.CheckUsable())
        {
            return false;
        }

        var length = Utf8.Write(text.AsUtf8(), GetFree(), out var isWhole);
        return Advance(length, isWhole);
    }

    public bool Append(in StringFormatValue value, StringSpan format = default)
    {
        if (!_bytes.CheckUsable())
        {
            return false;
        }

        var length = value.Write(GetFree(), format.AsUtf8(), out var isWhole);
        return Advance(length, isWhole);
    }

    public bool AppendFormat(
        StringSpan template,
        in StringFormatValue value0)
    {
        return AppendFormat(template, 1, value0, default(StringFormatValue), default(StringFormatValue), default(StringFormatValue));
    }

    public bool AppendFormat(
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        return AppendFormat(template, 2, value0, value1, default(StringFormatValue), default(StringFormatValue));
    }

    public bool AppendFormat(
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        return AppendFormat(template, 3, value0, value1, value2, default(StringFormatValue));
    }

    public bool AppendFormat(
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        return AppendFormat(template, 4, value0, value1, value2, value3);
    }

    [EndsRef]
    public bool Insert(int index, StringSpan text)
    {
        if (!_bytes.CheckUsable())
        {
            return false;
        }

        var before = _bytes.Count;
        if (index < 0 || index > before)
        {
            Checks.Fail("A StringBounded of {0} bytes was asked to insert at byte {1}."u8, before, index);
            return false;
        }

        if (text.Length > Capacity - before)
        {
            Checks.Fail("A StringBounded of {0} bytes is full, so what was inserted into it is left out."u8, Capacity);
            return false;
        }

        var bytes = _bytes.GetMemory();
        bytes[index..before].CopyTo(bytes[(index + text.Length)..]);
        text.AsUtf8().CopyTo(bytes[index..]);
        _bytes.SetCount(before + text.Length);
        return true;
    }

    [EndsRef]
    public void Remove(int index, int length)
    {
        if (!_bytes.CheckUsable())
        {
            return;
        }

        var before = _bytes.Count;
        if (index < 0 || length < 0 || index + length > before)
        {
            Checks.Fail("A StringBounded of {0} bytes was asked to remove {1} bytes at byte {2}."u8, before, length, index);
            return;
        }

        var bytes = _bytes.GetMemory();
        bytes[(index + length)..before].CopyTo(bytes[index..]);
        _bytes.SetCount(before - length);
    }

    public bool Equals(StringBounded other)
    {
        return AsUtf8().SequenceEqual(other.AsUtf8());
    }

    [EndsRef]
    public void Destroy()
    {
        _bytes.Destroy();
    }

    internal static bool CheckCapacity(int capacity, MemoryCallSite callSite)
    {
        if (ArrayFunctions.IsCapacityValid<byte>(capacity))
        {
            return true;
        }

        Checks.Fail("A StringBounded was asked for a capacity of {0} bytes at {1}."u8, capacity, callSite);
        return false;
    }

    private bool AppendFormat(
        StringSpan template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        if (!_bytes.CheckUsable())
        {
            return false;
        }

        var length = Strings.Format(GetFree(), template.AsUtf8(), valueCount, value0, value1, value2, value3, out var isWhole);
        return Advance(length, isWhole);
    }

    private Span<byte> GetFree()
    {
        return _bytes.GetMemory()[_bytes.Count..];
    }

    private bool Advance(int length, bool isWhole)
    {
        _bytes.SetCount(_bytes.Count + length);
        if (!isWhole && Checks.IsEnabled)
        {
            Checks.Fail("A StringBounded of {0} bytes is full, so the end of what was added to it is left out."u8, Capacity);
        }

        return isWhole;
    }
}
