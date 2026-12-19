// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringFormatDigits
{
    private const uint LimbBase = 1_000_000_000;
    private const int LimbDigits = 9;
    private const int MaximumLimbs = 96;
    private const int MaximumSignificantDigits = 18;
    private const int TwoPowerStep = 29;
    private const int FivePowerStep = 12;
    private const uint FivePowerOfStep = 244_140_625;

    public static ulong GetSignificant(
        double magnitude,
        int count,
        out int exponent)
    {
        Span<byte> digits = stackalloc byte[MaximumSignificantDigits];
        var written = GetExact(magnitude, digits[..(count + 1)], out exponent, out var hasMore);
        var significant = 0UL;
        for (var i = 0; i < count; i++)
        {
            significant = (significant * 10) + (i < written ? digits[i] : 0UL);
        }

        if (written <= count)
        {
            return significant;
        }

        var next = digits[count];
        var isRoundedUp = next > 5 || (next == 5 && (hasMore || (significant & 1) == 1));
        if (!isRoundedUp)
        {
            return significant;
        }

        significant++;
        if (significant == GetPowerOfTen(count))
        {
            significant /= 10;
            exponent++;
        }

        return significant;
    }

    public static ulong GetPowerOfTen(int power)
    {
        var result = 1UL;
        for (var i = 0; i < power; i++)
        {
            result *= 10;
        }

        return result;
    }

    private static int GetExact(
        double magnitude,
        Span<byte> digits,
        out int exponent,
        out bool hasMore)
    {
        var bits = BitConverter.DoubleToUInt64Bits(magnitude);
        var biasedExponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = bits & ((1UL << 52) - 1);
        var binaryExponent = biasedExponent == 0 ? -1074 : biasedExponent - 1075;
        if (biasedExponent != 0)
        {
            mantissa |= 1UL << 52;
        }

        while ((mantissa & 1) == 0)
        {
            mantissa >>= 1;
            binaryExponent++;
        }

        Span<uint> limbs = stackalloc uint[MaximumLimbs];
        limbs[0] = (uint)(mantissa % LimbBase);
        limbs[1] = (uint)(mantissa / LimbBase % LimbBase);
        limbs[2] = (uint)(mantissa / LimbBase / LimbBase);
        var limbCount = limbs[2] != 0 ? 3 : limbs[1] != 0 ? 2 : 1;
        for (var power = binaryExponent; power > 0; power -= TwoPowerStep)
        {
            limbCount = Multiply(limbs, limbCount, 1U << Math.Min(power, TwoPowerStep));
        }

        for (var power = -binaryExponent; power > 0; power -= FivePowerStep)
        {
            limbCount = Multiply(limbs, limbCount, power >= FivePowerStep ? FivePowerOfStep : (uint)GetPowerOfFive(power));
        }

        var topDigits = CountDigits(limbs[limbCount - 1]);
        exponent = topDigits - 1 + ((limbCount - 1) * LimbDigits) + Math.Min(binaryExponent, 0);
        return ReadDigits(limbs[..limbCount], topDigits, digits, out hasMore);
    }

    private static int ReadDigits(
        ReadOnlySpan<uint> limbs,
        int topDigits,
        Span<byte> digits,
        out bool hasMore)
    {
        var written = 0;
        hasMore = false;
        for (var limb = limbs.Length - 1; limb >= 0; limb--)
        {
            var value = limbs[limb];
            var digitCount = limb == limbs.Length - 1 ? topDigits : LimbDigits;
            var divisor = (uint)GetPowerOfTen(digitCount - 1);
            for (var i = 0; i < digitCount; i++)
            {
                var digit = (byte)(value / divisor);
                value %= divisor;
                divisor /= 10;
                if (written < digits.Length)
                {
                    digits[written++] = digit;
                }
                else if (digit != 0)
                {
                    hasMore = true;
                    return written;
                }
            }
        }

        return written;
    }

    private static int Multiply(
        Span<uint> limbs,
        int limbCount,
        uint factor)
    {
        var carry = 0UL;
        for (var i = 0; i < limbCount; i++)
        {
            var product = ((ulong)limbs[i] * factor) + carry;
            limbs[i] = (uint)(product % LimbBase);
            carry = product / LimbBase;
        }

        while (carry != 0)
        {
            limbs[limbCount++] = (uint)(carry % LimbBase);
            carry /= LimbBase;
        }

        return limbCount;
    }

    private static ulong GetPowerOfFive(int power)
    {
        var result = 1UL;
        for (var i = 0; i < power; i++)
        {
            result *= 5;
        }

        return result;
    }

    private static int CountDigits(uint value)
    {
        var count = 1;
        while (value >= 10)
        {
            value /= 10;
            count++;
        }

        return count;
    }
}
