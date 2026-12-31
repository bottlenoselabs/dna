// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct Shape
{
    public Vector2 Center;
    public Vector2 HalfSize;
    public Vector2 ClipMinimum;
    public Vector2 ClipMaximum;
    public Vector4 CornerRadii;
    public Vector4 KindValues;
    public ulong Image;
    public Vector2 Right;
    public float BorderWidth;
    public float OutsetPixels;
    public ShapeWidthUnit WidthUnit;
    public int PlaneIndex;
    public int RingSlice;
    public ShapeKind Kind;
    public float DistanceRange;
    public float Deviation;
    public Color Color;
    public Color BorderColor;
    public float Hue;
    public float HalfThickness;

    public static Vector2 LowestClip => new(float.MinValue);

    public static Vector2 HighestClip => new(float.MaxValue);
}
