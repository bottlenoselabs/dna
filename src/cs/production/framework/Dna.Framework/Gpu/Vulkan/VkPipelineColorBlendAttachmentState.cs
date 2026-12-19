// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkPipelineColorBlendAttachmentState
{
    public uint BlendEnable;
    public uint SourceColorBlendFactor;
    public uint DestinationColorBlendFactor;
    public uint ColorBlendOp;
    public uint SourceAlphaBlendFactor;
    public uint DestinationAlphaBlendFactor;
    public uint AlphaBlendOp;
    public uint ColorWriteMask;
}
