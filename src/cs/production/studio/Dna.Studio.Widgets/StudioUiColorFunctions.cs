// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

internal static class StudioUiColorFunctions
{
    private const int DigitsOfAColor = 6;
    private const int DigitsWithOpacity = 8;
    private const int DigitsPerPart = 2;

    public static Vector3 ToHueSaturationBrightness(ColorSrgb color)
    {
        var parts = color.ToVector4();
        var brightness = MathF.Max(parts.X, MathF.Max(parts.Y, parts.Z));
        var range = brightness - MathF.Min(parts.X, MathF.Min(parts.Y, parts.Z));
        if (range <= 0)
        {
            return new Vector3(0, 0, brightness);
        }

        var sextant = brightness == parts.X
            ? (parts.Y - parts.Z) / range
            : brightness == parts.Y
                ? 2 + ((parts.Z - parts.X) / range)
                : 4 + ((parts.X - parts.Y) / range);
        var hue = sextant / 6;
        return new Vector3(hue < 0 ? hue + 1 : hue, range / brightness, brightness);
    }

    public static ColorSrgb FromHueSaturationBrightness(Vector3 picked, byte opacity)
    {
        var red = GetPart(picked, 0);
        var green = GetPart(picked, 2f / 3);
        var blue = GetPart(picked, 1f / 3);
        return ColorSrgb.FromVector4(new Vector4(red, green, blue, 1)) with { A = opacity };
    }

    public static void WriteHex(
        ref StringBounded text,
        ColorSrgb color,
        bool hasOpacity)
    {
        text.Clear();
        _ = text.AppendFormat(
            "#{0:x2}{1:x2}{2:x2}"u8,
            color.R,
            color.G,
            color.B);
        if (hasOpacity)
        {
            _ = text.AppendFormat("{0:x2}"u8, color.A);
        }
    }

    public static bool TryReadHex(
        StringSpan text,
        bool hasOpacity,
        ref ColorSrgb color)
    {
        var utf8 = text.AsUtf8();
        var digits = utf8.StartsWith((byte)'#') ? utf8[1..] : utf8;
        var isWithOpacity = hasOpacity && digits.Length == DigitsWithOpacity;
        if (digits.Length != DigitsOfAColor && !isWithOpacity)
        {
            return false;
        }

        Span<byte> parts = [0, 0, 0, color.A];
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

    private static float GetPart(Vector3 picked, float turn)
    {
        var turned = picked.X + turn;
        var fromPrimary = MathF.Abs(((turned - MathF.Floor(turned)) * 6) - 3);
        var pure = Math.Clamp(fromPrimary - 1, 0, 1);
        return picked.Z * (1 + (picked.Y * (pure - 1)));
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
}
