// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct StringSpan
{
    private readonly ReadOnlySpan<byte> _utf8;

    public StringSpan(ReadOnlySpan<byte> utf8)
    {
        _utf8 = utf8;
    }

    public int Length => _utf8.Length;

    public bool IsEmpty => _utf8.IsEmpty;

    public static implicit operator StringSpan(ReadOnlySpan<byte> utf8)
    {
        return new StringSpan(utf8);
    }

    public static bool operator ==(StringSpan left, StringSpan right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(StringSpan left, StringSpan right)
    {
        return !left.Equals(right);
    }

    public static StringSpan FromReadOnlySpan(ReadOnlySpan<byte> utf8)
    {
        return new StringSpan(utf8);
    }

    public ReadOnlySpan<byte> AsUtf8()
    {
        return _utf8;
    }

    public bool Equals(StringSpan other)
    {
        return _utf8.SequenceEqual(other._utf8);
    }
}
