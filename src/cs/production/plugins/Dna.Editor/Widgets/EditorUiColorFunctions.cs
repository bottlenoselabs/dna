// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal static class EditorUiColorFunctions
{
    private const float LargestByte = 255;
    private const int DigitsOfAColor = 6;
    private const int DigitsWithOpacity = 8;
    private const int DigitsPerPart = 2;

    public static Vector3 ToHueSaturationBrightness(Vector4 color)
    {
        var brightness = MathF.Max(color.X, MathF.Max(color.Y, color.Z));
        var range = brightness - MathF.Min(color.X, MathF.Min(color.Y, color.Z));
        if (range <= 0)
        {
            return new Vector3(0, 0, brightness);
        }

        var sextant = brightness == color.X
            ? (color.Y - color.Z) / range
            : brightness == color.Y
                ? 2 + ((color.Z - color.X) / range)
                : 4 + ((color.X - color.Y) / range);
        var hue = sextant / 6;
        return new Vector3(hue < 0 ? hue + 1 : hue, range / brightness, brightness);
    }

    public static Vector4 FromHueSaturationBrightness(Vector3 picked, float opacity)
    {
        var red = GetPart(picked, 0);
        var green = GetPart(picked, 2f / 3);
        var blue = GetPart(picked, 1f / 3);
        return Round(new Vector4(red, green, blue, opacity));
    }

    public static Vector4 Round(Vector4 color)
    {
        return new Vector4(
            ToByte(color.X) / LargestByte,
            ToByte(color.Y) / LargestByte,
            ToByte(color.Z) / LargestByte,
            ToByte(color.W) / LargestByte);
    }

    public static void WriteHex(
        ref StringBounded text,
        Vector4 color,
        bool hasOpacity)
    {
        text.Clear();
        _ = text.AppendFormat(
            "#{0:x2}{1:x2}{2:x2}"u8,
            ToByte(color.X),
            ToByte(color.Y),
            ToByte(color.Z));
        if (hasOpacity)
        {
            _ = text.AppendFormat("{0:x2}"u8, ToByte(color.W));
        }
    }

    public static bool TryReadHex(
        StringSpan text,
        bool hasOpacity,
        ref Vector4 color)
    {
        var utf8 = text.AsUtf8();
        var digits = utf8.StartsWith((byte)'#') ? utf8[1..] : utf8;
        var isWithOpacity = hasOpacity && digits.Length == DigitsWithOpacity;
        if (digits.Length != DigitsOfAColor && !isWithOpacity)
        {
            return false;
        }

        Span<float> parts = [0, 0, 0, color.W];
        for (var i = 0; i < digits.Length / DigitsPerPart; i++)
        {
            var high = ReadDigit(digits[i * DigitsPerPart]);
            var low = ReadDigit(digits[(i * DigitsPerPart) + 1]);
            if (high < 0 || low < 0)
            {
                return false;
            }

            parts[i] = ((high * 16) + low) / LargestByte;
        }

        color = new Vector4(parts[0], parts[1], parts[2], parts[3]);
        return true;
    }

    private static float GetPart(Vector3 picked, float turn)
    {
        var turned = picked.X + turn;
        var fromPrimary = MathF.Abs(((turned - MathF.Floor(turned)) * 6) - 3);
        var pure = Math.Clamp(fromPrimary - 1, 0, 1);
        return picked.Z * (1 + (picked.Y * (pure - 1)));
    }

    private static int ToByte(float part)
    {
        return (int)MathF.Round(Math.Clamp(part, 0, 1) * LargestByte);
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
