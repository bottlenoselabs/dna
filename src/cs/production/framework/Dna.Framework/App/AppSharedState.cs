// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AppSharedState
{
    public bool HasWindow;
    public bool IsRecordingOrReplaying;
    public bool IsReplaying;
    public bool IsSafeMode;
    public bool IsMultiplayer;
    public bool IsFullScreen;
    public bool IsMouseKeptInWindow;
    public bool IsClient;
    public int FrameRateTarget;
    public int DisplayFrameRate;
    public StringBounded ImagePath;
    public FileFolder ImageFolder;
    public AppImageStatus ImageStatus;
    public delegate*<void> AfterCrash;
}
