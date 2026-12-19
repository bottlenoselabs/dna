// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct UiQuad
{
    public Vector2 TopLeft;
    public Vector2 BottomRight;
    public Vector2 GlyphTopLeft;
    public uint Glyph;
    public uint IsFilled;
    public Vector4 Color;
}
