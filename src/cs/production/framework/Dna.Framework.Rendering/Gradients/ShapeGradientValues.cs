// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct ShapeGradientValues
{
    public Vector4 StartColor;
    public Vector4 EndColor;
    public Vector2 Start;
    public Vector2 TowardEnd;
    public ShapeGradientKind Kind;
    public ShapeGradientRepeat Repeat;
    public int IsOnShape;
    public int FirstStop;
    public int StopCount;
    public int Unused1;
    public int Unused2;
    public int Unused3;
}
