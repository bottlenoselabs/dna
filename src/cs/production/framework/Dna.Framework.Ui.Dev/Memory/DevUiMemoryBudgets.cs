// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiMemoryBudgets
{
    public TimeSpan ReadAt;
    public DevUiMemoryRows Rows;
    public int SelectedRow;
    public int FirstShownRow;
    public int EndShownRow;
    public UiRectangle Table;
    public float NoticeHeight;
}
