// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

internal struct StudioUiTable
{
    public Vector2 TopLeft;
    public float Width;
    public float Height;
    public float RowTop;
    public float WidthOfColumnsWithOne;
    public float WidestTextOfSharedColumns;
    public int SharedColumnCount;
    public uint RowId;
    public int RowCount;
    public int CellCount;
    public bool IsOpen;
    public bool HasHeader;
    public bool IsRowInSight;
    public bool CanRowOpen;
    public bool IsRowOpen;
    public bool IsInDetail;
    public float DetailOuterIndent;
    public float DetailOuterWidth;
}
