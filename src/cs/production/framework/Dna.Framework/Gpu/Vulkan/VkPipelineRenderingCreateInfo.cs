// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkPipelineRenderingCreateInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint ViewMask;
    public uint ColorAttachmentCount;
    public uint* ColorAttachmentFormats;
    public uint DepthAttachmentFormat;
    public uint StencilAttachmentFormat;
}
