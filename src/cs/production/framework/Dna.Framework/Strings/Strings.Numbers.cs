// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Strings
{
    private const long MaximumSeconds = (long.MaxValue / TimeSpan.TicksPerSecond) - 1;
    private const int MaximumSecondsLength = 32;
    private const int MaximumFloatLength = 64;
    private const int MaximumExponent = 400;
    private const int MaximumSignificantDigits = 18;
    private const int ShortestFloatPrecision = 6;
    private const int RoundTripFloatPrecision = 9;

    public static bool ReadSeconds(
        ReadOnlySpan<byte> utf8,
        out TimeSpan value)
    {
        value = default;
        var point = utf8.IndexOf((byte)'.');
        var whole = point < 0 ? utf8 : utf8[..point];
        var fraction = point < 0 ? default : utf8[(point + 1)..];
        if ((whole.IsEmpty && fraction.IsEmpty) || !IsDigits(whole) || !IsDigits(fraction))
        {
            return false;
        }

        long seconds = 0;
        if (!whole.IsEmpty && (StringUtf8.ReadInteger(whole, out seconds) != whole.Length || seconds > MaximumSeconds))
        {
            return false;
        }

        long fractionTicks = 0;
        var scale = TimeSpan.TicksPerSecond;
        foreach (var digit in fraction)
        {
            scale /= 10;
            fractionTicks += (digit - '0') * scale;
        }

        value = new TimeSpan((seconds * TimeSpan.TicksPerSecond) + fractionTicks);
        return true;
    }

    public static int WriteSeconds(
        TimeSpan value,
        Span<byte> destination,
        out bool isWhole)
    {
        Span<byte> text = stackalloc byte[MaximumSecondsLength];
        var ticks = value.Ticks;
        var length = 0;
        if (ticks < 0)
        {
            text[length++] = (byte)'-';
            ticks = ticks == long.MinValue ? long.MaxValue : -ticks;
        }

        length += WriteDigits((ulong)(ticks / TimeSpan.TicksPerSecond), text[length..]);
        var fraction = ticks % TimeSpan.TicksPerSecond;
        if (fraction != 0)
        {
            text[length++] = (byte)'.';
            for (var scale = TimeSpan.TicksPerSecond / 10; fraction != 0; scale /= 10)
            {
                text[length++] = (byte)('0' + (fraction / scale));
                fraction %= scale;
            }
        }

        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    public static bool ReadFloat(
        ReadOnlySpan<byte> utf8,
        out float value)
    {
        value = 0;
        var index = 0;
        var isNegative = !utf8.IsEmpty && utf8[0] == (byte)'-';
        if (!utf8.IsEmpty && (isNegative || utf8[0] == (byte)'+'))
        {
            index++;
        }

        ulong significand = 0;
        var significantDigits = 0;
        var exponent = 0;
        var hasDigits = false;
        while (index < utf8.Length && (uint)(utf8[index] - '0') <= 9)
        {
            AddDigit(utf8[index], ref significand, ref significantDigits, ref exponent, false);
            hasDigits = true;
            index++;
        }

        if (index < utf8.Length && utf8[index] == (byte)'.')
        {
            index++;
            while (index < utf8.Length && (uint)(utf8[index] - '0') <= 9)
            {
                AddDigit(utf8[index], ref significand, ref significantDigits, ref exponent, true);
                hasDigits = true;
                index++;
            }
        }

        if (!hasDigits)
        {
            return false;
        }

        if (index < utf8.Length && utf8[index] is (byte)'E' or (byte)'e')
        {
            var exponentLength = StringUtf8.ReadInteger(utf8[(index + 1)..], out int written);
            if (exponentLength == 0 || written is < -MaximumExponent or > MaximumExponent)
            {
                return false;
            }

            exponent += written;
            index += exponentLength + 1;
        }

        if (index != utf8.Length)
        {
            return false;
        }

        double magnitude = significand;
        for (var i = 0; i < exponent; i++)
        {
            magnitude *= 10;
        }

        for (var i = 0; i > exponent; i--)
        {
            magnitude /= 10;
        }

        var result = (float)(isNegative ? -magnitude : magnitude);
        if (!float.IsFinite(result))
        {
            return false;
        }

        value = result;
        return true;
    }

    public static int WriteFloat(
        float value,
        Span<byte> destination,
        out bool isWhole)
    {
        Span<byte> text = stackalloc byte[MaximumFloatLength];
        var length = 0;
        for (var precision = ShortestFloatPrecision; precision <= RoundTripFloatPrecision; precision++)
        {
            length = StringFormatNumbers.WriteFloat(value, precision, default, text, out _);
            if (ReadFloat(text[..length], out var read) && read.Equals(value))
            {
                break;
            }
        }

        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    private static void AddDigit(
        byte digit,
        ref ulong significand,
        ref int significantDigits,
        ref int exponent,
        bool isFraction)
    {
        if (significantDigits < MaximumSignificantDigits)
        {
            significand = (significand * 10) + (uint)(digit - '0');
            significantDigits += significand == 0 ? 0 : 1;
            exponent -= isFraction ? 1 : 0;
            return;
        }

        exponent += isFraction ? 0 : 1;
    }

    private static bool IsDigits(ReadOnlySpan<byte> utf8)
    {
        foreach (var character in utf8)
        {
            if ((uint)(character - '0') > 9)
            {
                return false;
            }
        }

        return true;
    }

    private static int WriteDigits(ulong value, Span<byte> destination)
    {
        Span<byte> digits = stackalloc byte[20];
        var count = 0;
        do
        {
            digits[count++] = (byte)('0' + (value % 10));
            value /= 10;
        }
        while (value != 0);

        for (var i = 0; i < count; i++)
        {
            destination[i] = digits[count - 1 - i];
        }

        return count;
    }
}
