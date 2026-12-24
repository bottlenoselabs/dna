// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct SystemState
{
    public ulong NameHash;
    public MemoryBlock Data;
    public SystemPhase Phase;
    public float BudgetShare;
    public int ProgressesPerRun;
    public delegate*<nint, World, void> Run;
    public delegate*<nint, void> Destroy;
    public EntityTypeFunctions Describer;
}
