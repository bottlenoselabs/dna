// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringFormatNumbers
{
    public const int SinglePrecision = 7;
    public const int DoublePrecision = 15;
    public const int MaximumDigits = 32;

    private const int MaximumSignificantDigits = 17;
    private const int MaximumLength = 384;
    private const int DefaultFixedDecimals = 2;

    public static int WriteSigned(
        long value,
        int size,
        ReadOnlySpan<byte> format,
        Span<byte> destination,
        out bool isWhole)
    {
        if (!TryRead(format, out var numberFormat))
        {
            return WriteUnknownFormat(format, out isWhole);
        }

        if (numberFormat.Style is StringNumberStyle.Hex or StringNumberStyle.HexLower)
        {
            var bits = size == sizeof(long) ? (ulong)value : (ulong)value & ((1UL << (size * 8)) - 1);
            return WriteInteger(bits, false, numberFormat, destination, out isWhole);
        }

        var magnitude = value < 0 ? (ulong)-(value + 1) + 1 : (ulong)value;
        return WriteInteger(magnitude, value < 0, numberFormat, destination, out isWhole);
    }

    public static int WriteUnsigned(
        ulong value,
        ReadOnlySpan<byte> format,
        Span<byte> destination,
        out bool isWhole)
    {
        if (!TryRead(format, out var numberFormat))
        {
            return WriteUnknownFormat(format, out isWhole);
        }

        return WriteInteger(value, false, numberFormat, destination, out isWhole);
    }

    public static int WriteFloat(
        double value,
        int precision,
        ReadOnlySpan<byte> format,
        Span<byte> destination,
        out bool isWhole)
    {
        if (!TryRead(format, out var numberFormat) || numberFormat.Style is StringNumberStyle.Hex or StringNumberStyle.HexLower or StringNumberStyle.Integer)
        {
            return WriteUnknownFormat(format, out isWhole);
        }

        if (double.IsNaN(value))
        {
            return StringUtf8.Write("NaN"u8, destination, out isWhole);
        }

        if (double.IsInfinity(value))
        {
            return StringUtf8.Write(value > 0 ? "Infinity"u8 : "-Infinity"u8, destination, out isWhole);
        }

        Span<byte> text = stackalloc byte[MaximumLength];
        var length = numberFormat.Style == StringNumberStyle.Shortest
            ? WriteShortest(value, precision, text)
            : WriteFixed(value, precision, numberFormat, text);
        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    private static int WriteInteger(
        ulong value,
        bool isNegative,
        StringNumberFormat format,
        Span<byte> destination,
        out bool isWhole)
    {
        Span<byte> text = stackalloc byte[MaximumLength];
        var length = 0;
        if (isNegative)
        {
            text[length++] = (byte)'-';
        }

        if (format.Style is StringNumberStyle.Hex or StringNumberStyle.HexLower)
        {
            length += WriteDigits(value, 16, format.Style == StringNumberStyle.HexLower, format.IntegerDigits, text[length..]);
            return StringUtf8.Write(text[..length], destination, out isWhole);
        }

        length += WriteDigits(value, 10, false, format.IntegerDigits, text[length..]);
        if (format.Style == StringNumberStyle.Fixed && format.MinimumDecimals > 0)
        {
            text[length++] = (byte)'.';
            text.Slice(length, format.MinimumDecimals).Fill((byte)'0');
            length += format.MinimumDecimals;
        }

        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    private static int WriteDigits(
        ulong value,
        uint radix,
        bool isLower,
        int minimumDigits,
        Span<byte> destination)
    {
        Span<byte> digits = stackalloc byte[64];
        var count = 0;
        do
        {
            var digit = (int)(value % radix);
            digits[count++] = (byte)(digit < 10 ? '0' + digit : (isLower ? 'a' : 'A') + digit - 10);
            value /= radix;
        }
        while (value != 0);

        var length = 0;
        for (var i = count; i < minimumDigits; i++)
        {
            destination[length++] = (byte)'0';
        }

        for (var i = count - 1; i >= 0; i--)
        {
            destination[length++] = digits[i];
        }

        return length;
    }

    private static int WriteFixed(
        double value,
        int precision,
        StringNumberFormat format,
        Span<byte> destination)
    {
        var magnitude = Math.Abs(value);
        Span<byte> digits = stackalloc byte[MaximumSignificantDigits];
        var digitCount = 0;
        var pointPosition = 0;
        if (magnitude > 0)
        {
            var significant = StringFormatDigits.GetSignificant(magnitude, precision, out var exponent);
            var dropped = precision - (exponent + 1 + format.MaximumDecimals);
            if (dropped <= 0)
            {
                digitCount = WriteDigits(significant, 10, false, 0, digits);
                pointPosition = exponent + 1;
            }
            else if (dropped <= precision)
            {
                var divisor = StringFormatDigits.GetPowerOfTen(dropped);
                var rounded = (significant / divisor) + (significant % divisor * 2 >= divisor ? 1UL : 0UL);
                if (rounded > 0)
                {
                    digitCount = WriteDigits(rounded, 10, false, 0, digits);
                    pointPosition = digitCount - format.MaximumDecimals;
                }
            }
        }

        var isNegative = value < 0 && digitCount > 0;
        return WriteLaidOut(digits[..digitCount], pointPosition, isNegative, format, destination);
    }

    private static int WriteShortest(
        double value,
        int precision,
        Span<byte> destination)
    {
        var magnitude = Math.Abs(value);
        if (magnitude == 0)
        {
            destination[0] = (byte)'0';
            return 1;
        }

        Span<byte> digits = stackalloc byte[MaximumSignificantDigits];
        var significant = StringFormatDigits.GetSignificant(magnitude, precision, out var exponent);
        var digitCount = WriteDigits(significant, 10, false, 0, digits);
        while (digitCount > 1 && digits[digitCount - 1] == '0')
        {
            digitCount--;
        }

        var length = 0;
        if (value < 0)
        {
            destination[length++] = (byte)'-';
        }

        if (exponent < -4 || exponent >= precision)
        {
            destination[length++] = digits[0];
            if (digitCount > 1)
            {
                destination[length++] = (byte)'.';
                digits[1..digitCount].CopyTo(destination[length..]);
                length += digitCount - 1;
            }

            destination[length++] = (byte)'E';
            destination[length++] = exponent < 0 ? (byte)'-' : (byte)'+';
            length += WriteDigits((ulong)Math.Abs(exponent), 10, false, 2, destination[length..]);
            return length;
        }

        var pointPosition = exponent + 1;
        var decimals = Math.Max(0, digitCount - pointPosition);
        var layout = new StringNumberFormat(StringNumberStyle.Fixed, 1, 0, decimals);
        return length + WriteLaidOut(digits[..digitCount], pointPosition, false, layout, destination[length..]);
    }

    private static int WriteLaidOut(
        ReadOnlySpan<byte> digits,
        int pointPosition,
        bool isNegative,
        StringNumberFormat format,
        Span<byte> destination)
    {
        var length = 0;
        if (isNegative)
        {
            destination[length++] = (byte)'-';
        }

        for (var i = Math.Max(pointPosition, 0); i < format.IntegerDigits; i++)
        {
            destination[length++] = (byte)'0';
        }

        for (var i = 0; i < pointPosition; i++)
        {
            destination[length++] = i < digits.Length ? digits[i] : (byte)'0';
        }

        var decimals = format.MaximumDecimals;
        while (decimals > format.MinimumDecimals && GetDigit(digits, pointPosition + decimals - 1) == '0')
        {
            decimals--;
        }

        if (decimals > 0)
        {
            destination[length++] = (byte)'.';
            for (var i = 0; i < decimals; i++)
            {
                destination[length++] = GetDigit(digits, pointPosition + i);
            }
        }

        return length;
    }

    private static byte GetDigit(ReadOnlySpan<byte> digits, int index)
    {
        return index >= 0 && index < digits.Length ? digits[index] : (byte)'0';
    }

    private static bool TryRead(
        ReadOnlySpan<byte> format,
        out StringNumberFormat numberFormat)
    {
        numberFormat = new StringNumberFormat(StringNumberStyle.Shortest, 1, 0, 0);
        if (format.IsEmpty)
        {
            return true;
        }

        var letter = format[0];
        if (letter is (byte)'X' or (byte)'x' or (byte)'D' or (byte)'d' or (byte)'F' or (byte)'f')
        {
            var hasDigits = TryReadCount(format[1..], out var count);
            if (!hasDigits && format.Length > 1)
            {
                return false;
            }

            numberFormat = letter switch
            {
                (byte)'X' => new StringNumberFormat(StringNumberStyle.Hex, Math.Max(count, 1), 0, 0),
                (byte)'x' => new StringNumberFormat(StringNumberStyle.HexLower, Math.Max(count, 1), 0, 0),
                (byte)'D' or (byte)'d' => new StringNumberFormat(StringNumberStyle.Integer, Math.Max(count, 1), 0, 0),
                _ => hasDigits
                    ? new StringNumberFormat(StringNumberStyle.Fixed, 1, count, count)
                    : new StringNumberFormat(StringNumberStyle.Fixed, 1, DefaultFixedDecimals, DefaultFixedDecimals)
            };
            return true;
        }

        return TryReadPattern(format, out numberFormat);
    }

    private static bool TryReadPattern(
        ReadOnlySpan<byte> format,
        out StringNumberFormat numberFormat)
    {
        numberFormat = default;
        var integerDigits = 0;
        var minimumDecimals = 0;
        var maximumDecimals = 0;
        var isDecimal = false;
        foreach (var character in format)
        {
            switch (character)
            {
                case (byte)'.' when !isDecimal:
                    isDecimal = true;
                    break;
                case (byte)'0' when !isDecimal:
                    integerDigits++;
                    break;
                case (byte)'#' when !isDecimal:
                    break;
                case (byte)'0' when maximumDecimals == minimumDecimals:
                    minimumDecimals++;
                    maximumDecimals++;
                    break;
                case (byte)'#' or (byte)'0':
                    maximumDecimals++;
                    break;
                default:
                    return false;
            }
        }

        if (integerDigits > MaximumDigits || maximumDecimals > MaximumDigits)
        {
            return false;
        }

        numberFormat = new StringNumberFormat(StringNumberStyle.Fixed, integerDigits, minimumDecimals, maximumDecimals);
        return true;
    }

    private static bool TryReadCount(
        ReadOnlySpan<byte> text,
        out int count)
    {
        count = 0;
        if (text.IsEmpty || text.Length > 2)
        {
            return false;
        }

        foreach (var character in text)
        {
            if (character is < (byte)'0' or > (byte)'9')
            {
                return false;
            }

            count = (count * 10) + character - '0';
        }

        return count <= MaximumDigits;
    }

    private static int WriteUnknownFormat(
        ReadOnlySpan<byte> format,
        out bool isWhole)
    {
        StringChecks.Fail("A value was given the format '{0}', which DNA doesn't know for it."u8, 1, new StringFormatValue(format));
        isWhole = true;
        return 0;
    }
}
