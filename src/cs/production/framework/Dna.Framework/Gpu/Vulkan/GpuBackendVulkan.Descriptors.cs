// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    private const int ArgumentsSize = sizeof(ulong);
    private const uint SamplerBinding = 0;
    private const uint SamplerDescriptor = 0;
    private const uint ShaderStages = 0x1 | 0x10 | 0x20;
    private const uint UpdateAfterBindPool = 2;
    private const uint UpdateAfterBind = 1;
    private const uint UpdateUnusedWhilePending = 2;
    private const uint PartiallyBound = 4;
    private const int NotSupportedLayout = int.MinValue;
    private const uint MinimumTextureCount = 64;

    private static bool CreateDescriptors(out Error error)
    {
        error = default;
        var samplerCount = (uint)GpuDevice.MaximumSamplerCount;
        var textureCount = (uint)GpuDevice.MaximumTextureCount;
        var result = CreateDescriptorSetLayout(samplerCount, textureCount);
        while (result == NotSupportedLayout && textureCount > MinimumTextureCount)
        {
            samplerCount /= 2;
            textureCount /= 2;
            result = CreateDescriptorSetLayout(samplerCount, textureCount);
        }

        _samplerCount = (int)samplerCount;
        _textureCount = (int)textureCount;
        if (result == 0)
        {
            result = CreateDescriptorSet(samplerCount, textureCount);
        }

        if (result == 0)
        {
            result = CreatePipelineLayout();
        }

        if (result == NotSupportedLayout)
        {
            error = new Error(ErrorCode.NotSupported, "This GPU can't keep enough textures and samplers in one descriptor set."u8);
            return false;
        }

        if (result != 0)
        {
            error = Error.Create(ErrorCode.NotSupported, "Vulkan couldn't create the GPU's descriptors: it failed with {0}."u8, result);
            return false;
        }

        return true;
    }

    private static int CreateDescriptorSetLayout(uint samplerCount, uint textureCount)
    {
        Span<VkDescriptorSetLayoutBinding> bindings = stackalloc VkDescriptorSetLayoutBinding[3];
        bindings[0] = ToBinding(SamplerBinding, SamplerDescriptor, samplerCount);
        bindings[1] = ToBinding(TextureBinding, TextureDescriptor, textureCount);
        bindings[2] = ToBinding(WritableTextureBinding, WritableTextureDescriptor, textureCount);
        Span<uint> bindingFlags = stackalloc uint[3];
        bindingFlags.Fill(UpdateAfterBind | UpdateUnusedWhilePending | PartiallyBound);
        fixed (VkDescriptorSetLayoutBinding* bindingsPointer = bindings)
        fixed (uint* bindingFlagsPointer = bindingFlags)
        {
            var flagsInfo = new VkDescriptorSetLayoutBindingFlagsCreateInfo
            {
                Type = VkStructureType.DescriptorSetLayoutBindingFlagsCreateInfo,
                BindingCount = (uint)bindingFlags.Length,
                BindingFlags = bindingFlagsPointer
            };
            var layoutInfo = new VkDescriptorSetLayoutCreateInfo
            {
                Type = VkStructureType.DescriptorSetLayoutCreateInfo,
                Next = &flagsInfo,
                Flags = UpdateAfterBindPool,
                BindingCount = (uint)bindings.Length,
                Bindings = bindingsPointer
            };
            var support = new VkDescriptorSetLayoutSupport
            {
                Type = VkStructureType.DescriptorSetLayoutSupport
            };
            ulong setLayout = 0;
            unsafe
            {
                VulkanFunctions.GetDescriptorSetLayoutSupport(Vulkan.Device, &layoutInfo, &support);
                if (support.Supported == 0)
                {
                    return NotSupportedLayout;
                }

                var result = VulkanFunctions.CreateDescriptorSetLayout(Vulkan.Device, &layoutInfo, null, &setLayout);
                _descriptorSetLayout = setLayout;
                return result;
            }
        }
    }

    private static int CreateDescriptorSet(uint samplerCount, uint textureCount)
    {
        Span<VkDescriptorPoolSize> poolSizes = stackalloc VkDescriptorPoolSize[3];
        poolSizes[0].Type = SamplerDescriptor;
        poolSizes[0].DescriptorCount = samplerCount;
        poolSizes[1].Type = TextureDescriptor;
        poolSizes[1].DescriptorCount = textureCount;
        poolSizes[2].Type = WritableTextureDescriptor;
        poolSizes[2].DescriptorCount = textureCount;
        var setLayout = _descriptorSetLayout;
        ulong pool = 0;
        ulong set = 0;
        fixed (VkDescriptorPoolSize* poolSizesPointer = poolSizes)
        {
            var poolInfo = new VkDescriptorPoolCreateInfo
            {
                Type = VkStructureType.DescriptorPoolCreateInfo,
                Flags = UpdateAfterBindPool,
                MaxSets = 1,
                PoolSizeCount = (uint)poolSizes.Length,
                PoolSizes = poolSizesPointer
            };
            unsafe
            {
                var result = VulkanFunctions.CreateDescriptorPool(Vulkan.Device, &poolInfo, null, &pool);
                _descriptorPool = pool;
                if (result != 0)
                {
                    return result;
                }

                var allocateInfo = new VkDescriptorSetAllocateInfo
                {
                    Type = VkStructureType.DescriptorSetAllocateInfo,
                    DescriptorPool = pool,
                    DescriptorSetCount = 1,
                    SetLayouts = &setLayout
                };
                result = VulkanFunctions.AllocateDescriptorSets(Vulkan.Device, &allocateInfo, &set);
                _descriptorSet = set;
                return result;
            }
        }
    }

    private static int CreatePipelineLayout()
    {
        var setLayout = _descriptorSetLayout;
        var pushRange = new VkPushConstantRange
        {
            StageFlags = ShaderStages,
            Size = ArgumentsSize
        };
        var pipelineLayoutInfo = new VkPipelineLayoutCreateInfo
        {
            Type = VkStructureType.PipelineLayoutCreateInfo,
            SetLayoutCount = 1,
            SetLayouts = &setLayout,
            PushConstantRangeCount = 1,
            PushConstantRanges = &pushRange
        };
        ulong pipelineLayout = 0;
        unsafe
        {
            var result = VulkanFunctions.CreatePipelineLayout(Vulkan.Device, &pipelineLayoutInfo, null, &pipelineLayout);
            _pipelineLayout = pipelineLayout;
            return result;
        }
    }

    private static void WriteTextureDescriptor(
        uint binding,
        uint descriptorType,
        uint slot,
        ulong view)
    {
        var imageInfo = new VkDescriptorImageInfo
        {
            ImageView = view,
            ImageLayout = GeneralLayout
        };
        WriteDescriptor(binding, descriptorType, slot, imageInfo);
    }

    private static void WriteSamplerDescriptor(uint slot, ulong sampler)
    {
        var imageInfo = new VkDescriptorImageInfo
        {
            Sampler = sampler
        };
        WriteDescriptor(SamplerBinding, SamplerDescriptor, slot, imageInfo);
    }

    private static void WriteDescriptor(
        uint binding,
        uint descriptorType,
        uint slot,
        VkDescriptorImageInfo imageInfo)
    {
        var write = new VkWriteDescriptorSet
        {
            Type = VkStructureType.WriteDescriptorSet,
            DestinationSet = _descriptorSet,
            DestinationBinding = binding,
            DestinationArrayElement = slot,
            DescriptorCount = 1,
            DescriptorType = descriptorType,
            ImageInfo = &imageInfo
        };
        _descriptorLock.Enter();
        unsafe
        {
            VulkanFunctions.UpdateDescriptorSets(Vulkan.Device, 1, &write, 0, null);
        }

        _descriptorLock.Exit();
    }

    private static void BindDescriptors(nint commands, uint bindPoint)
    {
        var set = _descriptorSet;
        unsafe
        {
            VulkanCommands.BindDescriptorSets(commands, bindPoint, _pipelineLayout, 0, 1, &set, 0, null);
        }
    }

    private static void PushArguments(nint commands, ulong arguments)
    {
        unsafe
        {
            VulkanCommands.PushConstants(commands, _pipelineLayout, ShaderStages, 0, ArgumentsSize, &arguments);
        }
    }

    private static VkDescriptorSetLayoutBinding ToBinding(
        uint binding,
        uint descriptorType,
        uint count)
    {
        return new VkDescriptorSetLayoutBinding
        {
            Binding = binding,
            DescriptorType = descriptorType,
            DescriptorCount = count,
            StageFlags = ShaderStages
        };
    }
}
