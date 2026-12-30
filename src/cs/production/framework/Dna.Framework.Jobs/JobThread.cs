// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct JobThread
{
    public JobFiber OwnStack;
    public int Fiber;
    public int LeftFiber;
    public Job LeftFiberWaitsFor;
    public Job OwnStackWaitsFor;
    public int SleepsOnSlot;
    public int WorkerNumber;
}
