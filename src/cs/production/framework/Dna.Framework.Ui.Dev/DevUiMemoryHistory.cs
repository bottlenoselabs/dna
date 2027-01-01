// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiMemoryHistory
{
    public bool IsLastMinuteShown;
    public bool IsStartOverAsked;
    public bool IsCursorHeld;
    public int CursorSecond;
    public UiRectangle Window;
    public UiRectangle Plot;
    public float NoticeHeight;
    public float InfoHeight;
    public float HintsHeight;
    public int StartSecond;
    public float PixelsPerSecond;
    public double PixelsPerByte;
}
