// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DevUiMemorySnapshots
{
    public DateTime StartTime;
    public int SavedCount;
    public int ToldCount;
    public long FrameNumber;
    public DevUiMemorySnapshotNotice Notice;
    public bool IsStartedByStudio;
}
