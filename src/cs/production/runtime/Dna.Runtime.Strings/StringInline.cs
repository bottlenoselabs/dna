// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public struct StringInline : IEquatable<StringInline>, IHashKey<StringInline>
{
    public const int MaximumLength = 31;

    private StringInlineBytes _bytes;
    private byte _length;

    public StringInline(ReadOnlySpan<byte> utf8)
    {
        _ = Append(utf8);
    }

    public readonly int Capacity => MaximumLength;

    public readonly int Length => _length;

    public readonly bool IsEmpty => _length == 0;

    public static implicit operator StringInline(ReadOnlySpan<byte> utf8)
    {
        return new StringInline(utf8);
    }

    public static implicit operator StringFormatValue(in StringInline value)
    {
        return value.ToStringFormatValue();
    }

    public static StringInline FromReadOnlySpan(ReadOnlySpan<byte> utf8)
    {
        return new StringInline(utf8);
    }

    public static bool operator ==(StringInline left, StringInline right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(StringInline left, StringInline right)
    {
        return !left.Equals(right);
    }

    static bool IHashKey<StringInline>.AreEqual(in StringInline left, in StringInline right)
    {
        return left.AsUtf8().SequenceEqual(right.AsUtf8());
    }

    static ulong IHashKey<StringInline>.GetHash(in StringInline key)
    {
        return Utf8.GetHash(key.AsUtf8());
    }

    [UnscopedRef]
    public readonly ReadOnlySpan<byte> AsUtf8()
    {
        return ((ReadOnlySpan<byte>)_bytes)[.._length];
    }

    [UnscopedRef]
    public readonly StringFormatValue ToStringFormatValue()
    {
        return new StringFormatValue(AsUtf8());
    }

    public void Clear()
    {
        _length = 0;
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

    public readonly bool Equals(StringInline other)
    {
        return AsUtf8().SequenceEqual(other.AsUtf8());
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

    [UnscopedRef]
    private Span<byte> GetFree()
    {
        return ((Span<byte>)_bytes)[_length..];
    }

    private bool Advance(int length, bool isWhole)
    {
        _length += (byte)length;
        if (!isWhole && Checks.IsEnabled)
        {
            Checks.Fail("A StringInline has at most {0} bytes of UTF-8, so the end of what was added to it, after '{1}', is left out."u8, MaximumLength, this);
        }

        return isWhole;
    }
}
