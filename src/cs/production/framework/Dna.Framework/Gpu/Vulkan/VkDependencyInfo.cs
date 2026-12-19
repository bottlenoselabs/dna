// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkDependencyInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint DependencyFlags;
    public uint MemoryBarrierCount;
    public VkMemoryBarrier2* MemoryBarriers;
    public uint BufferMemoryBarrierCount;
    public void* BufferMemoryBarriers;
    public uint ImageMemoryBarrierCount;
    public VkImageMemoryBarrier2* ImageMemoryBarriers;
}
