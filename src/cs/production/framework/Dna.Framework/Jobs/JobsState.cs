// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct JobsState
{
    public MemoryLock Lock;
    public int FirstFree;
    public int FirstFreeLink;
    public int FirstFreeResult;
    public int Signal;
    public int SleepingCount;
    public int WaitingJobCount;
    public int ReadyJobCount;
    public int IsStopping;
    public int StartedWorkerCount;
}
