// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct UiQuad
{
    public Vector2 TopLeft;
    public Vector2 BottomRight;
    public Vector2 ShapeTopLeft;
    public Vector2 ShapeBottomRight;
    public Vector4 CornerRadii;
    public Vector4 Color;
    public Vector4 BorderColor;
    public ulong Image;
    public float TexelsPerPixel;
    public float BorderWidth;
    public uint Index;
    public UiQuadKind Kind;
}
