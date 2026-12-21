// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct UiTimeline
{
    public UiRectangle Box;
    public UiRectangle Lane;
    public uint Id;
    public float KeysLeft;
    public float KeysWidth;
    public float DurationSeconds;
    public float Seconds;
    public int FramesPerSecond;
    public int TrackCount;
    public int KeyCount;
    public bool IsTrackOpen;
}
