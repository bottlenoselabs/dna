// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public struct ColorSrgb : IEquatable<ColorSrgb>
{
    private const float LargestByte = 255;
    private const float LargestLinearByte = 10;
    private const float LinearDivisor = 12.92f;
    private const float CurveOffset = 0.055f;
    private const float CurvePower = 2.4f;
    private const int DigitsOfAColor = 6;
    private const int DigitsWithOpacity = 8;
    private const int DigitsPerPart = 2;

    public byte R;
    public byte G;
    public byte B;
    public byte A;

    public ColorSrgb(
        byte r,
        byte g,
        byte b,
        byte a = byte.MaxValue)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public readonly float Opacity => A / LargestByte;

    public static bool operator ==(ColorSrgb left, ColorSrgb right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ColorSrgb left, ColorSrgb right)
    {
        return !left.Equals(right);
    }

    public static ColorSrgb FromHex(StringSpan hex)
    {
        if (!TryParse(hex, out var color))
        {
            Checks.Fail("ColorSrgb.FromHex takes 6 hexadecimal digits, or 8 with an opacity, such as #4c9dff."u8);
        }

        return color;
    }

    public static bool TryParse(StringSpan hex, out ColorSrgb color)
    {
        color = default;
        var utf8 = hex.AsUtf8();
        var digits = utf8.StartsWith((byte)'#') ? utf8[1..] : utf8;
        if (digits.Length is not (DigitsOfAColor or DigitsWithOpacity))
        {
            return false;
        }

        Span<byte> parts = [0, 0, 0, byte.MaxValue];
        for (var i = 0; i < digits.Length / DigitsPerPart; i++)
        {
            var high = ReadDigit(digits[i * DigitsPerPart]);
            var low = ReadDigit(digits[(i * DigitsPerPart) + 1]);
            if (high < 0 || low < 0)
            {
                return false;
            }

            parts[i] = (byte)((high * 16) + low);
        }

        color = new ColorSrgb(parts[0], parts[1], parts[2], parts[3]);
        return true;
    }

    public static ColorSrgb FromVector4(Vector4 color)
    {
        return new ColorSrgb(
            ToByte(color.X),
            ToByte(color.Y),
            ToByte(color.Z),
            ToByte(color.W));
    }

    public static ColorSrgb Lerp(
        ColorSrgb start,
        ColorSrgb end,
        float share)
    {
        return FromVector4(Vector4.Lerp(start.ToVector4(), end.ToVector4(), share));
    }

    public readonly ColorSrgb WithOpacity(float opacity)
    {
        return new ColorSrgb(
            R,
            G,
            B,
            ToByte(opacity));
    }

    public readonly Vector4 ToVector4()
    {
        return new Vector4(R, G, B, A) / LargestByte;
    }

    public readonly Vector4 ToLinear()
    {
        return new Vector4(
            ToLinear(R),
            ToLinear(G),
            ToLinear(B),
            A / LargestByte);
    }

    public readonly bool Equals(ColorSrgb other)
    {
        return R == other.R && G == other.G && B == other.B && A == other.A;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is ColorSrgb other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return R | (G << 8) | (B << 16) | (A << 24);
    }

    private static int ReadDigit(byte digit)
    {
        return digit switch
        {
            >= (byte)'0' and <= (byte)'9' => digit - '0',
            >= (byte)'a' and <= (byte)'f' => digit - 'a' + 10,
            >= (byte)'A' and <= (byte)'F' => digit - 'A' + 10,
            _ => -1
        };
    }

    private static byte ToByte(float part)
    {
        return (byte)MathF.Round(Math.Clamp(part, 0, 1) * LargestByte);
    }

    private static float ToLinear(byte part)
    {
        var share = part / LargestByte;
        return part <= LargestLinearByte
            ? share / LinearDivisor
            : Maths.Pow((share + CurveOffset) / (1 + CurveOffset), CurvePower);
    }
}
