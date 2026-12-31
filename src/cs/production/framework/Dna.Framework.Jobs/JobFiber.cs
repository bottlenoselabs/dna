// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct JobFiber
{
    public nint StackPointer;
    public MemoryStack LocalStack;
    public nint BatchData;
    public long OtherTicks;
    public FrameStage Stage;
    public bool IsInJob;
    public int Next;
}
