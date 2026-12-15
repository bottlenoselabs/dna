// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

[StructLayout(LayoutKind.Sequential)]
internal struct TextOnScreen
{
    public Vector2 ScreenSize;
    public float PixelsPerFontPixel;
    public float Unused;
    public ulong Glyphs;
    public ulong Characters;
}
