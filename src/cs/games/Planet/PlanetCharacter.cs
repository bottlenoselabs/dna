// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

[StructLayout(LayoutKind.Sequential)]
internal struct PlanetCharacter
{
    public int Column;
    public int Row;
    public int Glyph;
}
