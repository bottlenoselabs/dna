// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    private const uint SampledUsage = 0x4;
    private const uint StorageImageUsage = 0x8;
    private const uint DepthTargetUsage = 0x20;
    private const uint FormatRgba8Unorm = 37;
    private const uint FormatRgba8Srgb = 43;
    private const uint FormatBgra8Srgb = 50;
    private const uint FormatRgba16Float = 97;
    private const uint Image2D = 1;
    private const uint View2D = 1;
    private const uint DepthAspect = 2;
    private const uint FilterNearest = 0;
    private const uint AddressRepeat = 0;
    private const uint AddressMirror = 1;
    private const uint AddressClamp = 2;
    private const float NoMipmapsLod = 0.25f;
    private const float AllMipmapsLod = 1000f;

    public static Result CreateSharedTexture(
        in GpuTextureOptions options,
        nint surface,
        int plane,
        ref GpuTextureState state)
    {
        return new Error(ErrorCode.NotSupported, "Textures can only be shared between programs with Metal."u8);
    }

    public static Result CreateTexture(
        in GpuTextureOptions options,
        bool isRenderTarget,
        ref GpuTextureState state)
    {
        var isDepth = options.Format == GpuPixelFormat.Depth32Float;
        var largestSide = (uint)Math.Max(options.Width, options.Height);
        var mipmapCount = options.HasMipmaps ? BitOperations.Log2(largestSide) + 1 : 1;
        var usage = isDepth ? DepthTargetUsage | SampledUsage : SampledUsage | TransferSourceUsage | TransferDestinationUsage;
        if (!isDepth && isRenderTarget)
        {
            usage |= ColorTargetUsage;
        }

        if (options.IsMultisampled)
        {
            usage = isDepth ? DepthTargetUsage : ColorTargetUsage;
        }

        if (options.IsWrittenByShaders)
        {
            usage |= StorageImageUsage;
        }

        var aspect = isDepth ? DepthAspect : ColorAspect;
        var format = ToFormat(options.Format);
        if (!CreateImage(options, format, usage, mipmapCount, ref state))
        {
            DestroyTexture(state);
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a texture of that size."u8);
        }

        state.View = CreateView(state.Image, format, aspect, (uint)mipmapCount);
        state.WritableView = options.IsWrittenByShaders ? CreateView(state.Image, format, aspect, 1) : 0;
        var slot = options.IsMultisampled ? 0 : _textureSlots.Take();
        if (state.View == 0 || (options.IsWrittenByShaders && state.WritableView == 0) || (slot == 0 && !options.IsMultisampled))
        {
            _textureSlots.Give(slot);
            DestroyTexture(state);
            return new Error(ErrorCode.OutOfMemory, "The GPU has no room left for a texture."u8);
        }

        state.MipmapCount = mipmapCount;
        state.GpuId = slot;
        if (slot != 0)
        {
            WriteTextureDescriptor(TextureBinding, TextureDescriptor, slot, state.View);
        }

        if (state.WritableView != 0)
        {
            WriteTextureDescriptor(WritableTextureBinding, WritableTextureDescriptor, slot, state.WritableView);
        }

        PrepareLayout(state.Image, aspect, (uint)mipmapCount);
        return Result.Success;
    }

    public static void DestroyTexture(in GpuTextureState state)
    {
        var device = Vulkan.Device;
        unsafe
        {
            VulkanFunctions.DestroyImageView(device, state.WritableView, null);
            VulkanFunctions.DestroyImageView(device, state.View, null);
            VulkanFunctions.DestroyImage(device, state.Image, null);
            VulkanFunctions.FreeMemory(device, state.Memory, null);
        }

        _textureSlots.Give((uint)state.GpuId);
    }

    public static Result CreateSampler(in GpuSamplerOptions options, out GpuSamplerState state)
    {
        state = default;
        var filter = options.Filter == GpuFilter.Linear ? FilterLinear : FilterNearest;
        var address = options.Wrap switch
        {
            GpuWrap.Repeat => AddressRepeat,
            GpuWrap.Mirror => AddressMirror,
            _ => AddressClamp
        };
        var samplerInfo = new VkSamplerCreateInfo
        {
            Type = VkStructureType.SamplerCreateInfo,
            MagFilter = filter,
            MinFilter = filter,
            MipmapMode = options.MipmapFilter == GpuMipmapFilter.Linear ? FilterLinear : FilterNearest,
            AddressModeU = address,
            AddressModeV = address,
            AddressModeW = address,
            CompareEnable = options.DepthCompare != GpuCompare.None ? 1u : 0u,
            CompareOp = ToCompare(options.DepthCompare),
            MaxLod = options.MipmapFilter == GpuMipmapFilter.None ? NoMipmapsLod : AllMipmapsLod
        };
        ulong sampler = 0;
        unsafe
        {
            if (VulkanFunctions.CreateSampler(Vulkan.Device, &samplerInfo, null, &sampler) != 0)
            {
                return new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the sampler."u8);
            }
        }

        var slot = _samplerSlots.Take();
        if (slot == 0)
        {
            unsafe
            {
                VulkanFunctions.DestroySampler(Vulkan.Device, sampler, null);
            }

            return new Error(ErrorCode.OutOfMemory, "The GPU has no room left for a sampler."u8);
        }

        state.Sampler = sampler;
        state.GpuId = slot;
        WriteSamplerDescriptor(slot, sampler);
        return Result.Success;
    }

    public static void DestroySampler(in GpuSamplerState state)
    {
        unsafe
        {
            VulkanFunctions.DestroySampler(Vulkan.Device, state.Sampler, null);
        }

        _samplerSlots.Give((uint)state.GpuId);
    }

    public static Result PrepareMipmaps(GpuPixelFormat format)
    {
        return Result.Success;
    }

    public static void ReadPixels(in GpuTextureState state, Span<byte> destination)
    {
        var size = (long)state.Width * state.Height * GpuTexture.BytesPerPixel;
        if (!CreateBuffer(size, TransferDestinationUsage, out var buffer, out var memory, out var address))
        {
            destination.Clear();
            return;
        }

        var region = new VkBufferImageCopy
        {
            ImageSubresource = ColorLevel(0),
            ImageExtent = ToExtent(state.Width, state.Height)
        };
        var commands = BeginImmediate();
        Barrier(commands);
        unsafe
        {
            VulkanFunctions.CmdCopyImageToBuffer(commands, state.Image, GeneralLayout, buffer, 1, &region);
        }

        BarrierToHost(commands);
        EndImmediate();
        var length = (int)Math.Min(size, destination.Length);
        unsafe
        {
            new ReadOnlySpan<byte>(address, length).CopyTo(destination);
        }

        DestroyBuffer(buffer, memory);
    }

    private static bool CreateImage(
        in GpuTextureOptions options,
        uint format,
        uint usage,
        int mipmapCount,
        ref GpuTextureState state)
    {
        var device = Vulkan.Device;
        var imageInfo = new VkImageCreateInfo
        {
            Type = VkStructureType.ImageCreateInfo,
            ImageType = Image2D,
            Format = format,
            Extent = ToExtent(options.Width, options.Height),
            MipLevels = (uint)mipmapCount,
            ArrayLayers = 1,
            Samples = options.IsMultisampled ? FourSamples : OneSample,
            Usage = usage,
            InitialLayout = UndefinedLayout
        };
        ulong image = 0;
        VkMemoryRequirements requirements;
        unsafe
        {
            if (VulkanFunctions.CreateImage(device, &imageInfo, null, &image) != 0)
            {
                return false;
            }

            VulkanFunctions.GetImageMemoryRequirements(device, image, &requirements);
        }

        state.Image = image;
        state.Memory = AllocateMemory(requirements, Vulkan.DeviceLocalMemory, Vulkan.AnyMemory, false);
        if (state.Memory == 0)
        {
            state.Memory = AllocateMemory(requirements, Vulkan.AnyMemory, Vulkan.AnyMemory, false);
        }

        unsafe
        {
            return state.Memory != 0 && VulkanFunctions.BindImageMemory(device, image, state.Memory, 0) == 0;
        }
    }

    private static ulong CreateView(
        ulong image,
        uint format,
        uint aspect,
        uint mipmapCount)
    {
        var viewInfo = new VkImageViewCreateInfo
        {
            Type = VkStructureType.ImageViewCreateInfo,
            Image = image,
            ViewType = View2D,
            Format = format,
            SubresourceRange = ToRange(aspect, mipmapCount)
        };
        ulong view = 0;
        unsafe
        {
            return VulkanFunctions.CreateImageView(Vulkan.Device, &viewInfo, null, &view) == 0 ? view : 0;
        }
    }

    private static void PrepareLayout(
        ulong image,
        uint aspect,
        uint mipmapCount)
    {
        var barrier = new VkImageMemoryBarrier2
        {
            Type = VkStructureType.ImageMemoryBarrier2,
            SourceStageMask = AllCommandsStage,
            DestinationStageMask = AllCommandsStage,
            DestinationAccessMask = MemoryReadAccess | MemoryWriteAccess,
            OldLayout = UndefinedLayout,
            NewLayout = GeneralLayout,
            SourceQueueFamilyIndex = IgnoredQueueFamily,
            DestinationQueueFamilyIndex = IgnoredQueueFamily,
            Image = image,
            SubresourceRange = ToRange(aspect, mipmapCount)
        };
        var dependencyInfo = new VkDependencyInfo
        {
            Type = VkStructureType.DependencyInfo,
            ImageMemoryBarrierCount = 1,
            ImageMemoryBarriers = &barrier
        };
        var commands = BeginImmediate();
        unsafe
        {
            VulkanCommands.Barrier(commands, &dependencyInfo);
        }

        EndImmediate();
    }

    private static VkImageSubresourceLayers ColorLevel(int level)
    {
        return new VkImageSubresourceLayers
        {
            AspectMask = ColorAspect,
            MipLevel = (uint)level,
            LayerCount = 1
        };
    }

    private static VkImageSubresourceRange ToRange(uint aspect, uint mipmapCount)
    {
        return new VkImageSubresourceRange
        {
            AspectMask = aspect,
            LevelCount = mipmapCount,
            LayerCount = 1
        };
    }

    private static VkExtent3D ToExtent(int width, int height)
    {
        return new VkExtent3D
        {
            Width = (uint)width,
            Height = (uint)height,
            Depth = 1
        };
    }

    private static VkOffset3D ToCorner(int width, int height)
    {
        return new VkOffset3D
        {
            X = width,
            Y = height,
            Z = 1
        };
    }

    private static uint ToCompare(GpuCompare compare)
    {
        return compare switch
        {
            GpuCompare.Less => 1,
            GpuCompare.Equal => 2,
            GpuCompare.LessOrEqual => 3,
            GpuCompare.Greater => 4,
            GpuCompare.GreaterOrEqual => 6,
            GpuCompare.None => CompareAlways,
            _ => CompareAlways
        };
    }

    private static uint ToFormat(GpuPixelFormat format)
    {
        return format switch
        {
            GpuPixelFormat.Bgra8Srgb => FormatBgra8Srgb,
            GpuPixelFormat.Rgba8Unorm => FormatRgba8Unorm,
            GpuPixelFormat.Rgba8Srgb => FormatRgba8Srgb,
            GpuPixelFormat.Rgba16Float => FormatRgba16Float,
            GpuPixelFormat.Depth32Float => FormatDepth32Float,
            GpuPixelFormat.None => 0,
            _ => 0
        };
    }
}
