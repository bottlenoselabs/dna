// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringChecks
{
    public static void Fail(
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1 = default,
        in StringFormatValue value2 = default,
        in StringFormatValue value3 = default,
        in StringFormatValue value4 = default,
        in StringFormatValue value5 = default)
    {
        Span<byte> message = stackalloc byte[FailedCheck.MaximumMessageBytes];
        var length = StringMessage.Format(message, template, valueCount, value0, value1, value2, value3, value4, value5);
        FailedCheck.EndTheGame(message[..length]);
    }
}
