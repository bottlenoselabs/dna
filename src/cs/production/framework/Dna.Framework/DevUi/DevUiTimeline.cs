// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiTimeline
{
    public bool IsShown;
    public long FrameNumber;
    public TimeSpan FrameShownAt;
    public long LostCount;
}
