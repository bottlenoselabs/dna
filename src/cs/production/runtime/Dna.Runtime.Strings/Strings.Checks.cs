// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static partial class Strings
{
    extension(Checks)
    {
        public static void Fail(
            ReadOnlySpan<byte> template,
            in StringFormatValue value0)
        {
            Fail(template, 1, value0, default, default, default, default, default);
        }

        public static void Fail(
            ReadOnlySpan<byte> template,
            in StringFormatValue value0,
            in StringFormatValue value1)
        {
            Fail(template, 2, value0, value1, default, default, default, default);
        }

        public static void Fail(
            ReadOnlySpan<byte> template,
            in StringFormatValue value0,
            in StringFormatValue value1,
            in StringFormatValue value2)
        {
            Fail(template, 3, value0, value1, value2, default, default, default);
        }

        public static void Fail(
            ReadOnlySpan<byte> template,
            in StringFormatValue value0,
            in StringFormatValue value1,
            in StringFormatValue value2,
            in StringFormatValue value3)
        {
            Fail(template, 4, value0, value1, value2, value3, default, default);
        }

        public static void Fail(
            ReadOnlySpan<byte> template,
            in StringFormatValue value0,
            in StringFormatValue value1,
            in StringFormatValue value2,
            in StringFormatValue value3,
            in StringFormatValue value4)
        {
            Fail(template, 5, value0, value1, value2, value3, value4, default);
        }

        public static void Fail(
            ReadOnlySpan<byte> template,
            in StringFormatValue value0,
            in StringFormatValue value1,
            in StringFormatValue value2,
            in StringFormatValue value3,
            in StringFormatValue value4,
            in StringFormatValue value5)
        {
            Fail(template, 6, value0, value1, value2, value3, value4, value5);
        }

        internal static void Fail(
            ReadOnlySpan<byte> template,
            long value0)
        {
            Fail(template, 1, value0, default, default, default, default, default);
        }

        internal static void Fail(
            ReadOnlySpan<byte> template,
            long value0,
            long value1)
        {
            Fail(template, 2, value0, value1, default, default, default, default);
        }

        internal static void Fail(
            ReadOnlySpan<byte> template,
            long value0,
            long value1,
            long value2)
        {
            Fail(template, 3, value0, value1, value2, default, default, default);
        }
    }

    private static void Fail(
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5)
    {
        Span<byte> message = stackalloc byte[Process.MaximumCrashMessageBytes];
        var length = StringMessage.Format(message, template, valueCount, value0, value1, value2, value3, value4, value5);
        Process.Crash(message[..length]);
    }
}
