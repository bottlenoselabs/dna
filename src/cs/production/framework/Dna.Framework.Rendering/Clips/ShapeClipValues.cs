// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct ShapeClipValues
{
    public Vector4 ToRight;
    public Vector4 ToUp;
    public Vector4 ToDepth;
    public Vector4 CornerRadii;
    public Vector2 HalfSize;
    public int OuterIndex;
    public float EdgePixels;
    public Vector2 DrawnMinimum;
    public Vector2 DrawnMaximum;
    public Vector2 PositionInTexture;
    public int IsDrawn;
    public int IsInverted;
}
