// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

internal struct MapChange
{
    public int Column;
    public int Row;
    public int TileBefore;
    public int TileAfter;
    public MapEntityChange EntityChange;
    public int EntityIndex;
    public MapEntity EntityBefore;
    public MapEntity EntityAfter;
    public bool IsStrokeStart;
}
