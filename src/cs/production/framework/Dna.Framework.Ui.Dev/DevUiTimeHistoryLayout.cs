// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiTimeHistoryLayout
{
    public UiRectangle Window;
    public UiRectangle Tracks;
    public float ThreadRowHeight;
    public float NoticeHeight;
    public float InfoHeight;
    public float LegendHeight;
    public float HintsHeight;
    public long FrameNumber;
    public long StartTicks;
    public long EndTicks;
    public double ShownStartTicks;
    public double PixelsPerTick;
    public int FirstWorker;
    public int WorkerCount;
}
