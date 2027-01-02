// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    private const uint VertexShader = 0x1;
    private const uint FragmentShader = 0x10;
    private const uint ComputeShader = 0x20;
    private const uint TriangleList = 3;
    private const uint CullNone = 0;
    private const uint CullBack = 2;
    private const uint FrontFaceCounterclockwise = 0;
    private const uint AllColorChannels = 0xF;
    private const uint BlendFactorOne = 1;
    private const uint BlendFactorSourceAlpha = 6;
    private const uint BlendFactorOneMinusSourceAlpha = 7;
    private const uint DynamicViewport = 0;
    private const uint DynamicScissor = 1;

    public static Result CreateRenderPipeline(scoped in GpuRenderPipelineOptions options, ref GpuRenderPipelineState state)
    {
        if (!VulkanShaders.CreateModule(options.Shader.Bytes, out var module, out var error))
        {
            return Result.FromError(error);
        }

        var hasEntryPoints = VulkanShaders.HasEntryPoint(options.Shader.Bytes, options.VertexEntryPoint, VulkanShaders.VertexStage, out error) &&
            (options.FragmentEntryPoint.IsEmpty || VulkanShaders.HasEntryPoint(options.Shader.Bytes, options.FragmentEntryPoint, VulkanShaders.FragmentStage, out error));
        if (hasEntryPoints)
        {
            state.Pipeline = state.HasColor ? CreateGraphicsPipeline(module, options, state.UsesDepth, false) : 0;
            state.DepthPipeline = CreateGraphicsPipeline(module, options, state.UsesDepth, true);
        }

        VulkanShaders.DestroyModule(module);
        if (!hasEntryPoints)
        {
            return Result.FromError(error);
        }

        if ((state.HasColor && state.Pipeline == 0) || state.DepthPipeline == 0)
        {
            DestroyRenderPipeline(state);
            return new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the pipeline."u8);
        }

        return Result.Success;
    }

    public static void DestroyRenderPipeline(in GpuRenderPipelineState state)
    {
        unsafe
        {
            VulkanFunctions.DestroyPipeline(Vulkan.Device, state.Pipeline, null);
            VulkanFunctions.DestroyPipeline(Vulkan.Device, state.DepthPipeline, null);
        }
    }

    public static Result CreateComputePipeline(
        scoped in GpuComputePipelineOptions options,
        int groupHeight,
        out GpuComputePipelineState state)
    {
        state = default;
        if (options.GroupWidth > Vulkan.MaximumGroupWidth || groupHeight > Vulkan.MaximumGroupHeight || options.GroupWidth * groupHeight > Vulkan.MaximumGroupInvocations)
        {
            return Error.Create(ErrorCode.NotSupported, "The compute pipeline's groups are {0} by {1}, and this GPU runs {2} times in a group at most."u8, options.GroupWidth, groupHeight, Vulkan.MaximumGroupInvocations);
        }

        if (!VulkanShaders.CreateModule(options.Shader.Bytes, out var module, out var error))
        {
            return Result.FromError(error);
        }

        if (!VulkanShaders.HasEntryPoint(options.Shader.Bytes, options.EntryPoint, VulkanShaders.ComputeStage, out error))
        {
            VulkanShaders.DestroyModule(module);
            return Result.FromError(error);
        }

        state.Pipeline = CreateComputePipeline(module, options.EntryPoint, options.GroupWidth, groupHeight);
        state.GroupWidth = options.GroupWidth;
        state.GroupHeight = groupHeight;
        VulkanShaders.DestroyModule(module);
        return state.Pipeline != 0
            ? Result.Success
            : new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the compute pipeline."u8);
    }

    public static void DestroyComputePipeline(in GpuComputePipelineState state)
    {
        unsafe
        {
            VulkanFunctions.DestroyPipeline(Vulkan.Device, state.Pipeline, null);
        }
    }

    private static ulong CreateGraphicsPipeline(
        ulong module,
        scoped in GpuRenderPipelineOptions options,
        bool usesDepth,
        bool hasDepthTarget)
    {
        Span<byte> vertexName = stackalloc byte[MaximumNameLength + 1];
        Span<byte> fragmentName = stackalloc byte[MaximumNameLength + 1];
        if (!Terminate(options.VertexEntryPoint, vertexName) || !Terminate(options.FragmentEntryPoint, fragmentName))
        {
            return 0;
        }

        var hasColor = options.ColorFormat != GpuPixelFormat.None;
        var stageCount = options.FragmentEntryPoint.IsEmpty ? 1 : 2;
        Span<VkPipelineShaderStageCreateInfo> stages = stackalloc VkPipelineShaderStageCreateInfo[2];
        Span<uint> dynamicStates = stackalloc uint[2];
        dynamicStates[0] = DynamicViewport;
        dynamicStates[1] = DynamicScissor;
        fixed (byte* vertexNamePointer = vertexName)
        fixed (byte* fragmentNamePointer = fragmentName)
        fixed (VkPipelineShaderStageCreateInfo* stagesPointer = stages)
        fixed (uint* dynamicStatesPointer = dynamicStates)
        {
            stages[0] = new VkPipelineShaderStageCreateInfo
            {
                Type = VkStructureType.PipelineShaderStageCreateInfo,
                Stage = VertexShader,
                Module = module,
                Name = vertexNamePointer
            };
            stages[1] = new VkPipelineShaderStageCreateInfo
            {
                Type = VkStructureType.PipelineShaderStageCreateInfo,
                Stage = FragmentShader,
                Module = module,
                Name = fragmentNamePointer
            };
            var vertexInput = new VkPipelineVertexInputStateCreateInfo
            {
                Type = VkStructureType.PipelineVertexInputStateCreateInfo
            };
            var inputAssembly = new VkPipelineInputAssemblyStateCreateInfo
            {
                Type = VkStructureType.PipelineInputAssemblyStateCreateInfo,
                Topology = TriangleList
            };
            var viewport = new VkPipelineViewportStateCreateInfo
            {
                Type = VkStructureType.PipelineViewportStateCreateInfo,
                ViewportCount = 1,
                ScissorCount = 1
            };
            var rasterization = new VkPipelineRasterizationStateCreateInfo
            {
                Type = VkStructureType.PipelineRasterizationStateCreateInfo,
                CullMode = options.Cull == GpuCull.Back ? CullBack : CullNone,
                FrontFace = FrontFaceCounterclockwise,
                LineWidth = 1
            };
            var multisample = new VkPipelineMultisampleStateCreateInfo
            {
                Type = VkStructureType.PipelineMultisampleStateCreateInfo,
                RasterizationSamples = options.IsMultisampled ? FourSamples : OneSample
            };
            var depthStencil = new VkPipelineDepthStencilStateCreateInfo
            {
                Type = VkStructureType.PipelineDepthStencilStateCreateInfo,
                DepthTestEnable = usesDepth ? 1u : 0u,
                DepthWriteEnable = usesDepth && options.IsDepthWritten ? 1u : 0u,
                DepthCompareOp = usesDepth ? ToCompare(options.DepthCompare) : CompareAlways
            };
            var blendAttachment = new VkPipelineColorBlendAttachmentState
            {
                ColorWriteMask = AllColorChannels
            };
            if (options.Blend != GpuBlend.None)
            {
                var destinationFactor = options.Blend == GpuBlend.Add ? BlendFactorOne : BlendFactorOneMinusSourceAlpha;
                var sourceFactor = options.Blend == GpuBlend.Premultiplied ? BlendFactorOne : BlendFactorSourceAlpha;
                blendAttachment.BlendEnable = 1;
                blendAttachment.SourceColorBlendFactor = sourceFactor;
                blendAttachment.DestinationColorBlendFactor = destinationFactor;
                blendAttachment.SourceAlphaBlendFactor = BlendFactorOne;
                blendAttachment.DestinationAlphaBlendFactor = destinationFactor;
            }

            var colorBlend = new VkPipelineColorBlendStateCreateInfo
            {
                Type = VkStructureType.PipelineColorBlendStateCreateInfo,
                AttachmentCount = hasColor ? 1u : 0u,
                Attachments = &blendAttachment
            };
            var dynamicState = new VkPipelineDynamicStateCreateInfo
            {
                Type = VkStructureType.PipelineDynamicStateCreateInfo,
                DynamicStateCount = (uint)dynamicStates.Length,
                DynamicStates = dynamicStatesPointer
            };
            var colorFormat = ToFormat(options.ColorFormat);
            var rendering = new VkPipelineRenderingCreateInfo
            {
                Type = VkStructureType.PipelineRenderingCreateInfo,
                ColorAttachmentCount = hasColor ? 1u : 0u,
                ColorAttachmentFormats = &colorFormat,
                DepthAttachmentFormat = hasDepthTarget ? FormatDepth32Float : 0
            };
            var pipelineInfo = new VkGraphicsPipelineCreateInfo
            {
                Type = VkStructureType.GraphicsPipelineCreateInfo,
                Next = &rendering,
                StageCount = (uint)stageCount,
                Stages = stagesPointer,
                VertexInputState = &vertexInput,
                InputAssemblyState = &inputAssembly,
                ViewportState = &viewport,
                RasterizationState = &rasterization,
                MultisampleState = &multisample,
                DepthStencilState = &depthStencil,
                ColorBlendState = &colorBlend,
                DynamicState = &dynamicState,
                Layout = _pipelineLayout,
                BasePipelineIndex = -1
            };
            ulong pipeline = 0;
            unsafe
            {
                return VulkanFunctions.CreateGraphicsPipelines(Vulkan.Device, 0, 1, &pipelineInfo, null, &pipeline) == 0 ? pipeline : 0;
            }
        }
    }

    private static ulong CreateComputePipeline(
        ulong module,
        StringSpan entryPoint,
        int groupWidth,
        int groupHeight)
    {
        Span<byte> name = stackalloc byte[MaximumNameLength + 1];
        if (!Terminate(entryPoint, name))
        {
            return 0;
        }

        Span<int> groupSize = stackalloc int[2];
        groupSize[0] = groupWidth;
        groupSize[1] = groupHeight;
        Span<VkSpecializationMapEntry> entries = stackalloc VkSpecializationMapEntry[2];
        for (var i = 0; i < entries.Length; i++)
        {
            entries[i].ConstantId = (uint)i;
            entries[i].Offset = (uint)(i * sizeof(int));
            entries[i].Size = sizeof(int);
        }

        fixed (byte* namePointer = name)
        fixed (int* groupSizePointer = groupSize)
        fixed (VkSpecializationMapEntry* entriesPointer = entries)
        {
            var specialization = new VkSpecializationInfo
            {
                MapEntryCount = (uint)entries.Length,
                MapEntries = entriesPointer,
                DataSize = (nuint)(groupSize.Length * sizeof(int)),
                Data = groupSizePointer
            };
            var pipelineInfo = new VkComputePipelineCreateInfo
            {
                Type = VkStructureType.ComputePipelineCreateInfo,
                Stage = new VkPipelineShaderStageCreateInfo
                {
                    Type = VkStructureType.PipelineShaderStageCreateInfo,
                    Stage = ComputeShader,
                    Module = module,
                    Name = namePointer,
                    SpecializationInfo = &specialization
                },
                Layout = _pipelineLayout,
                BasePipelineIndex = -1
            };
            ulong pipeline = 0;
            unsafe
            {
                return VulkanFunctions.CreateComputePipelines(Vulkan.Device, 0, 1, &pipelineInfo, null, &pipeline) == 0 ? pipeline : 0;
            }
        }
    }
}
