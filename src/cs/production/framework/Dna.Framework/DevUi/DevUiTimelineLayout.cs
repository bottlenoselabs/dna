// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiTimelineLayout
{
    public UiRectangle Window;
    public UiRectangle Tracks;
    public float ThreadRowHeight;
    public float LegendHeight;
    public long FrameNumber;
    public long StartTicks;
    public long EndTicks;
    public double PixelsPerTick;
    public int WorkerCount;
}
