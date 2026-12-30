// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct Shape
{
    public Vector2 Center;
    public Vector2 HalfSize;
    public Vector2 Right;
    public float CornerRadius;
    public float OutsetPixels;
    public Vector4 Color;
    public Vector4 BorderColor;
    public float BorderWidth;
    public ShapeWidthUnit WidthUnit;
    public int PlaneIndex;
    public int RingSlice;
}
