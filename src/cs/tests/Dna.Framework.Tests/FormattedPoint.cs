// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct FormattedPoint(int x, int y) : IStringFormattable
{
    public int X { get; } = x;

    public int Y { get; } = y;

    public static implicit operator StringFormatValue(in FormattedPoint value)
    {
        return StringFormatValue.From(in value);
    }

    public int Write(
        Span<byte> destination,
        ReadOnlySpan<byte> format,
        out bool isWhole)
    {
        var length = StringUtf8.Write("("u8, destination, out isWhole);
        length += StringFormatValue.FromInt32(X).Write(destination[length..], format, out isWhole);
        length += StringUtf8.Write(", "u8, destination[length..], out isWhole);
        length += StringFormatValue.FromInt32(Y).Write(destination[length..], format, out isWhole);
        length += StringUtf8.Write(")"u8, destination[length..], out isWhole);
        return length;
    }
}
