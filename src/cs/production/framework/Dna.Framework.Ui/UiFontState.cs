// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiFontState
{
    public UiFontFaces Faces;
    public UiFontStyles Styles;
    public ArrayBounded<int> CodePoints;
    public ArrayBounded<Vector4> Cells;
    public ArrayBounded<UiGlyph> Glyphs;
    public UiAtlasState Atlas;
    public bool IsMissingLogged;
    public bool IsBrokenTextLogged;
}
