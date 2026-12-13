// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct NativeQueueState
{
    public MemoryBlock Header;
    public MemoryBlock Data;
    public int Head;
    public int Count;
    public int Capacity;
}
