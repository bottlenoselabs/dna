// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiTimeline
{
    public bool IsShown;
    public long FrameNumber;
    public TimeSpan FrameShownAt;
    public bool IsFrameChosen;
    public long CaughtFrame;
    public bool IsFocused;
    public bool HasHadAKeyDown;
    public bool IsPauseSwitched;
    public bool IsGamePaused;
    public bool IsPausedByTimeline;
    public DevUiTimelineZoom Zoom;
    public int FirstShownWorker;
    public bool IsBlockSelected;
    public ProfilerStage SelectedStage;
    public int SelectedThread;
    public int SelectedIndex;
    public StringInline SelectedName;
    public bool IsOnlyThisNameShown;
    public int SameNameCount;
    public long SameNameTicks;

    public readonly bool IsAnythingSelected => IsBlockSelected || SelectedStage != ProfilerStage.None;
}
