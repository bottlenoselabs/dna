// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkWriteDescriptorSet
{
    public VkStructureType Type;
    public void* Next;
    public ulong DestinationSet;
    public uint DestinationBinding;
    public uint DestinationArrayElement;
    public uint DescriptorCount;
    public uint DescriptorType;
    public VkDescriptorImageInfo* ImageInfo;
    public void* BufferInfo;
    public void* TexelBufferView;
}
