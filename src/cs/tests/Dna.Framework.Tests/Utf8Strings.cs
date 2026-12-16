// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class Utf8Strings
{
    private const int MaximumLength = 4096;

    public static string ToString(in StringFormatValue value, ReadOnlySpan<byte> format = default)
    {
        var text = new byte[MaximumLength];
        var length = value.Write(text, format, out _);
        return Encoding.UTF8.GetString(text, 0, length);
    }
}
