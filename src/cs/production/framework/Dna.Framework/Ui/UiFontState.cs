// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiFontState
{
    public ArrayFixed<UiFontFaceState> Faces;
    public ArrayFixed<UiTextStyleState> Styles;
    public ArrayFixed<int> CodePoints;
    public ArrayFixed<Vector4> Cells;
    public ArrayFixed<UiGlyph> Glyphs;
    public GpuTexture Texture;
    public Vector2 AtlasSize;
    public float DistanceRange;
    public bool IsMissingLogged;
}
