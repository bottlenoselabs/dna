// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkRenderingAttachmentInfo
{
    public VkStructureType Type;
    public void* Next;
    public ulong ImageView;
    public uint ImageLayout;
    public uint ResolveMode;
    public ulong ResolveImageView;
    public uint ResolveImageLayout;
    public uint LoadOp;
    public uint StoreOp;
    public VkClearValue ClearValue;
}
