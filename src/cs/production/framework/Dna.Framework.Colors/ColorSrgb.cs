// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public struct ColorSrgb
{
    private const float LargestByte = 255;
    private const float LargestLinearByte = 10;
    private const float LinearDivisor = 12.92f;
    private const float CurveOffset = 0.055f;
    private const float CurvePower = 2.4f;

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

    private static float ToLinear(byte part)
    {
        var share = part / LargestByte;
        return part <= LargestLinearByte
            ? share / LinearDivisor
            : Maths.Pow((share + CurveOffset) / (1 + CurveOffset), CurvePower);
    }
}
