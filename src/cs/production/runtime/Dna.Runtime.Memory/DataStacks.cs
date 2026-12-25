// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal struct DataStacks
{
    public MemoryLock Lock;
    public DataStackState* First;
    public DataStackState* FirstFree;
    public int ReservedCount;
}
