// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringMessage
{
    private static ReadOnlySpan<byte> Ellipsis => "…"u8;

    public static int Format(
        Span<byte> destination,
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5)
    {
        var length = StringFormat.Write(destination, template, valueCount, value0, value1, value2, value3, value4, value5, out var isWhole);
        if (isWhole)
        {
            return length;
        }

        length = StringUtf8.Write(destination[..length], destination[..^Ellipsis.Length], out _);
        Ellipsis.CopyTo(destination[length..]);
        return length + Ellipsis.Length;
    }
}
