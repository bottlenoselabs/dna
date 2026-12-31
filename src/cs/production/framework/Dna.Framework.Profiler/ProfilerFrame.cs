// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ProfilerFrame
{
    public long Number;
    public long StartTicks;
    public long EndTicks;
    public long GpuStartTicks;
    public long GpuEndTicks;
    public ArrayBounded<ProfilerEvent> Events;
    public ProfilerFrameThreads Threads;
}
