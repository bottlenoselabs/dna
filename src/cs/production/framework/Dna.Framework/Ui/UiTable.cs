// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiTable
{
    public Vector2 TopLeft;
    public float Width;
    public float WidthOfColumnsWithOne;
    public float WidestTextOfSharedColumns;
    public int SharedColumnCount;
    public int RowCount;
    public int CellCount;
    public bool IsOpen;
    public bool HasHeader;
    public bool IsRowInSight;
}
