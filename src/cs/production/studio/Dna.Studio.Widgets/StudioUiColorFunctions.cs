// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

internal static class StudioUiColorFunctions
{
    private const int DigitsWithOpacity = 8;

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
        if (!ColorSrgb.TryParse(text, out var typed))
        {
            return false;
        }

        var isWithOpacity = text.Length >= DigitsWithOpacity;
        if (isWithOpacity && !hasOpacity)
        {
            return false;
        }

        color = isWithOpacity ? typed : typed with { A = color.A };
        return true;
    }

    private static float GetPart(Vector3 picked, float turn)
    {
        var turned = picked.X + turn;
        var fromPrimary = MathF.Abs(((turned - MathF.Floor(turned)) * 6) - 3);
        var pure = Math.Clamp(fromPrimary - 1, 0, 1);
        return picked.Z * (1 + (picked.Y * (pure - 1)));
    }
}
