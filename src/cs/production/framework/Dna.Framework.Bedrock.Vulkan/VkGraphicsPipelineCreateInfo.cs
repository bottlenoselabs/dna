// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkGraphicsPipelineCreateInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint Flags;
    public uint StageCount;
    public VkPipelineShaderStageCreateInfo* Stages;
    public VkPipelineVertexInputStateCreateInfo* VertexInputState;
    public VkPipelineInputAssemblyStateCreateInfo* InputAssemblyState;
    public void* TessellationState;
    public VkPipelineViewportStateCreateInfo* ViewportState;
    public VkPipelineRasterizationStateCreateInfo* RasterizationState;
    public VkPipelineMultisampleStateCreateInfo* MultisampleState;
    public VkPipelineDepthStencilStateCreateInfo* DepthStencilState;
    public VkPipelineColorBlendStateCreateInfo* ColorBlendState;
    public VkPipelineDynamicStateCreateInfo* DynamicState;
    public ulong Layout;
    public ulong RenderPass;
    public uint Subpass;
    public ulong BasePipelineHandle;
    public int BasePipelineIndex;
}
