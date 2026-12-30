// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkPipelineColorBlendStateCreateInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint Flags;
    public uint LogicOpEnable;
    public uint LogicOp;
    public uint AttachmentCount;
    public VkPipelineColorBlendAttachmentState* Attachments;
    public float BlendRed;
    public float BlendGreen;
    public float BlendBlue;
    public float BlendAlpha;
}
