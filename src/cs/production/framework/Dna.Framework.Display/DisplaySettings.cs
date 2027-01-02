// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DisplaySettings
{
    public bool IsFullScreen;
    public bool IsFullScreenRead;
    public bool IsFullScreenKept;
    public bool IsMouseKeptInWindow;
    public bool IsMouseHidden;
    public bool IsReplaying;
    public bool IsShownInStudio;
    public int FrameRate;
    public int FrameRateTarget;
}
