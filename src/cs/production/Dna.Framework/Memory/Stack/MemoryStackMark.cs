// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct MemoryStackMark(
    int allocatorId,
    long offset,
    bool isUpper)
{
    public int AllocatorId { get; } = allocatorId;

    public long Offset { get; } = offset;

    public bool IsUpper { get; } = isUpper;
}
