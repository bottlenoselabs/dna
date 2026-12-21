// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct UiListBox
{
    public UiRectangle Rows;
    public uint Id;
    public uint ChosenId;
    public int RowCount;
    public float Scroll;
    public float NextScroll;
    public bool IsScrolling;
    public bool IsFocused;
}
