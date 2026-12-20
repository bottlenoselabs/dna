// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct MemoryPluginRegistry
{
    public MemoryRegistryState Records;
    public int Generation;
    public uint LastIdGeneration;
    public MemoryLock StatesLock;
    public int StateCount;
    public MemoryPluginStates States;
    public int StatesSizeBytes;
    public MemoryPluginStateBytes StateBytes;
    public MemoryRegistryThreadAllocations ThreadAllocations;
}
