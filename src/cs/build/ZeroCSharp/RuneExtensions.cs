// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;

namespace System.Text;

internal static class RuneExtensions
{
    extension(Rune)
    {
        public static OperationStatus DecodeFromUtf8(
            ReadOnlySpan<byte> source,
            out Rune result,
            out int bytesConsumed)
        {
            result = Rune.ReplacementChar;
            if (source.IsEmpty)
            {
                bytesConsumed = 0;
                return OperationStatus.NeedMoreData;
            }

            int first = source[0];
            if (first < 0x80)
            {
                result = new Rune(first);
                bytesConsumed = 1;
                return OperationStatus.Done;
            }

            int length;
            int value;
            var lowest = 0x80;
            var highest = 0xBF;
            if (first is >= 0xC2 and <= 0xDF)
            {
                length = 2;
                value = first & 0x1F;
            }
            else if (first is >= 0xE0 and <= 0xEF)
            {
                length = 3;
                value = first & 0x0F;
                lowest = first == 0xE0 ? 0xA0 : lowest;
                highest = first == 0xED ? 0x9F : highest;
            }
            else if (first is >= 0xF0 and <= 0xF4)
            {
                length = 4;
                value = first & 0x07;
                lowest = first == 0xF0 ? 0x90 : lowest;
                highest = first == 0xF4 ? 0x8F : highest;
            }
            else
            {
                bytesConsumed = 1;
                return OperationStatus.InvalidData;
            }

            for (var index = 1; index < length; index++)
            {
                if (index == source.Length)
                {
                    bytesConsumed = index;
                    return OperationStatus.NeedMoreData;
                }

                int next = source[index];
                if (next < lowest || next > highest)
                {
                    bytesConsumed = index;
                    return OperationStatus.InvalidData;
                }

                value = (value << 6) | (next & 0x3F);
                lowest = 0x80;
                highest = 0xBF;
            }

            result = new Rune(value);
            bytesConsumed = length;
            return OperationStatus.Done;
        }
    }
}
