// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct MemoryLiveBlock
{
    public const nint Empty = 0;
    public const nint Removed = -1;

    public nint Address;
    public nuint Size;
    public uint AllocatorId;
    public int CallSite;
    public long Number;

    public readonly bool IsLent => Address is not Empty and not Removed;
}
