// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkImageMemoryBarrier2
{
    public VkStructureType Type;
    public void* Next;
    public ulong SourceStageMask;
    public ulong SourceAccessMask;
    public ulong DestinationStageMask;
    public ulong DestinationAccessMask;
    public uint OldLayout;
    public uint NewLayout;
    public uint SourceQueueFamilyIndex;
    public uint DestinationQueueFamilyIndex;
    public ulong Image;
    public VkImageSubresourceRange SubresourceRange;
}
