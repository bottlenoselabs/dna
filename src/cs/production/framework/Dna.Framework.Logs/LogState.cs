// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct LogState
{
    public MemoryLock Lock;
    public long FirstNumber;
    public long LastNumber;
    public long TextEnd;
    public nint File;
    public long FileBytes;
    public bool IsReadByAProgram;
    public LogCounts Counts;
    public LogEntryStates Entries;
    public LogText Text;
}
