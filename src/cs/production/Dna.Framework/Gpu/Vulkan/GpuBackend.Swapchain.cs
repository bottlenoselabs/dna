// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackend
{
    private const int MaximumSwapchainImageCount = 16;
    private const int AcquireSemaphoreCount = MaximumSwapchainImageCount + 1;
    private const int MaximumSurfaceFormatCount = 64;
    private const int NoImage = -1;
    private const uint PresentSourceLayout = 1000001002;
    private const uint SrgbNonlinearColorSpace = 0;
    private const uint FifoPresentMode = 2;
    private const uint OpaqueCompositeAlpha = 1;
    private const uint ExclusiveSharing = 0;
    private const uint UndefinedExtent = uint.MaxValue;
    private const ulong AcquireTimeout = 1_000_000_000;
    private const int SuboptimalResult = 1000001003;
    private const int OutOfDateResult = -1000001004;

    private static Window _window;
    private static GpuFormat _swapchainFormat;
    private static ulong _swapchain;
    private static ulong _swapchainCommandPool;
    private static uint _swapchainWidth;
    private static uint _swapchainHeight;
    private static uint _drawableWidth;
    private static uint _drawableHeight;
    private static int _swapchainImageCount;
    private static VulkanSwapchainImages _swapchainImages;
    private static VulkanAcquireSemaphores _acquireSemaphores;
    private static int _nextAcquireSemaphore;
    private static int _acquiredImage;
    private static int _acquiredSemaphore;
    private static bool _isSwapchainOutOfDate;

    public static bool Acquire(out GpuTextureState state)
    {
        state = default;
        if (!_window.IsAlive)
        {
            return false;
        }

        if (_window.TakeChangedDrawableSize(out var size))
        {
            _drawableWidth = (uint)size.Width;
            _drawableHeight = (uint)size.Height;
            _isSwapchainOutOfDate |= _drawableWidth != _swapchainWidth || _drawableHeight != _swapchainHeight;
        }

        if ((_swapchain == 0 || _isSwapchainOutOfDate) && !RecreateSwapchain())
        {
            return false;
        }

        var result = AcquireImage(out var imageIndex, out var semaphoreIndex);
        if (result == OutOfDateResult)
        {
            if (!RecreateSwapchain())
            {
                return false;
            }

            result = AcquireImage(out imageIndex, out semaphoreIndex);
        }

        if (result == SuboptimalResult)
        {
            _isSwapchainOutOfDate = true;
        }
        else if (result != 0)
        {
            return false;
        }

        _acquiredImage = (int)imageIndex;
        _acquiredSemaphore = semaphoreIndex;
        ref var image = ref _swapchainImages[(int)imageIndex];
        state.Image = image.Image;
        state.View = image.View;
        state.SwapchainImage = imageIndex;
        state.IsSwapchain = true;
        state.Width = (int)_swapchainWidth;
        state.Height = (int)_swapchainHeight;
        state.MipmapCount = 1;
        state.Format = _swapchainFormat;
        return true;
    }

    public static void ReleaseFrame(in GpuTextureState state)
    {
        if (!state.IsSwapchain || _acquiredImage == NoImage || _acquiredImage != (int)state.SwapchainImage)
        {
            return;
        }

        ref var image = ref _swapchainImages[_acquiredImage];
        Span<VkCommandBufferSubmitInfo> commandInfos = stackalloc VkCommandBufferSubmitInfo[2];
        commandInfos[0] = ToCommandInfo(image.PrepareCommands);
        commandInfos[1] = ToCommandInfo(image.PresentCommands);
        var waitInfo = ToSemaphoreInfo(_acquireSemaphores[_acquiredSemaphore].Semaphore, 0);
        var signalInfo = ToSemaphoreInfo(image.PresentSemaphore, 0);
        fixed (VkCommandBufferSubmitInfo* commandInfosPointer = commandInfos)
        {
            var submitInfo = new VkSubmitInfo2
            {
                Type = VkStructureType.SubmitInfo2,
                WaitSemaphoreInfoCount = 1,
                WaitSemaphoreInfos = &waitInfo,
                CommandBufferInfoCount = (uint)commandInfos.Length,
                CommandBufferInfos = commandInfosPointer,
                SignalSemaphoreInfoCount = 1,
                SignalSemaphoreInfos = &signalInfo
            };
            _queueLock.Enter();
            unsafe
            {
                _ = VulkanFunctions.QueueSubmit2(VulkanDevice.Queue, 1, &submitInfo, 0);
            }

            _ = Present(image.PresentSemaphore, (uint)_acquiredImage);
            unsafe
            {
                _ = VulkanFunctions.QueueWaitIdle(VulkanDevice.Queue);
            }

            _queueLock.Exit();
        }

        _acquireSemaphores[_acquiredSemaphore].WaitingTimeline = 0;
        _acquiredImage = NoImage;
    }

    public static void SubmitAndPresent(
        in GpuCommandPoolState commands,
        in GpuTextureState frame,
        ref GpuTimelineState completion,
        ulong completionValue)
    {
        ref var image = ref _swapchainImages[(int)frame.SwapchainImage];
        ref var acquire = ref _acquireSemaphores[_acquiredSemaphore];
        Span<VkCommandBufferSubmitInfo> commandInfos = stackalloc VkCommandBufferSubmitInfo[3];
        commandInfos[0] = ToCommandInfo(image.PrepareCommands);
        commandInfos[1] = ToCommandInfo(commands.CommandBuffer);
        commandInfos[2] = ToCommandInfo(image.PresentCommands);
        var waitInfo = ToSemaphoreInfo(acquire.Semaphore, 0);
        Span<VkSemaphoreSubmitInfo> signalInfos = stackalloc VkSemaphoreSubmitInfo[2];
        signalInfos[0] = ToSemaphoreInfo(completion.Semaphore, completionValue);
        signalInfos[1] = ToSemaphoreInfo(image.PresentSemaphore, 0);
        int presented;
        fixed (VkCommandBufferSubmitInfo* commandInfosPointer = commandInfos)
        fixed (VkSemaphoreSubmitInfo* signalInfosPointer = signalInfos)
        {
            var submitInfo = new VkSubmitInfo2
            {
                Type = VkStructureType.SubmitInfo2,
                WaitSemaphoreInfoCount = 1,
                WaitSemaphoreInfos = &waitInfo,
                CommandBufferInfoCount = (uint)commandInfos.Length,
                CommandBufferInfos = commandInfosPointer,
                SignalSemaphoreInfoCount = (uint)signalInfos.Length,
                SignalSemaphoreInfos = signalInfosPointer
            };
            _queueLock.Enter();
            unsafe
            {
                _ = VulkanFunctions.QueueSubmit2(VulkanDevice.Queue, 1, &submitInfo, 0);
            }

            presented = Present(image.PresentSemaphore, frame.SwapchainImage);
            _queueLock.Exit();
        }

        acquire.WaitingTimeline = completion.Semaphore;
        acquire.WaitingValue = completionValue;
        _acquiredImage = NoImage;
        if (presented is OutOfDateResult or SuboptimalResult)
        {
            _isSwapchainOutOfDate = true;
        }
    }

    private static bool InitializeSwapchain(
        Window window,
        GpuFormat format,
        out Error error)
    {
        error = default;
        _window = window;
        _swapchainFormat = format;
        _acquiredImage = NoImage;
        if (!IsSurfaceFormatSupported(ToFormat(format)))
        {
            error = Error.Create(ErrorCode.NotSupported, "The window can't show pictures in the swapchain's format, {0}."u8, (int)format);
            return false;
        }

        for (var i = 0; i < AcquireSemaphoreCount; i++)
        {
            var semaphore = CreateBinarySemaphore();
            if (semaphore == 0)
            {
                error = new Error(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create the semaphores for the window's pictures."u8);
                return false;
            }

            _acquireSemaphores[i].Semaphore = semaphore;
        }

        return true;
    }

    private static void ShutdownSwapchain()
    {
        DestroySwapchainImages();
        unsafe
        {
            if (_swapchain != 0)
            {
                VulkanFunctions.DestroySwapchain(VulkanDevice.Device, _swapchain, null);
            }

            for (var i = 0; i < AcquireSemaphoreCount; i++)
            {
                if (_acquireSemaphores[i].Semaphore != 0)
                {
                    VulkanFunctions.DestroySemaphore(VulkanDevice.Device, _acquireSemaphores[i].Semaphore, null);
                }
            }
        }

        _window = default;
        _swapchain = 0;
        _swapchainWidth = 0;
        _swapchainHeight = 0;
        _drawableWidth = 0;
        _drawableHeight = 0;
        _swapchainImages = default;
        _acquireSemaphores = default;
        _nextAcquireSemaphore = 0;
        _acquiredImage = NoImage;
        _acquiredSemaphore = 0;
        _isSwapchainOutOfDate = false;
    }

    private static bool IsSurfaceFormatSupported(uint format)
    {
        Span<VkSurfaceFormat> formats = stackalloc VkSurfaceFormat[MaximumSurfaceFormatCount];
        var count = (uint)formats.Length;
        fixed (VkSurfaceFormat* formatsPointer = formats)
        {
            unsafe
            {
                _ = VulkanFunctions.GetPhysicalDeviceSurfaceFormats(VulkanDevice.PhysicalDevice, VulkanDevice.Surface, &count, formatsPointer);
            }
        }

        for (var i = 0; i < (int)Math.Min(count, MaximumSurfaceFormatCount); i++)
        {
            if (formats[i].Format == format && formats[i].ColorSpace == SrgbNonlinearColorSpace)
            {
                return true;
            }
        }

        return false;
    }

    private static int AcquireImage(out uint imageIndex, out int semaphoreIndex)
    {
        semaphoreIndex = _nextAcquireSemaphore;
        ref var acquire = ref _acquireSemaphores[semaphoreIndex];
        WaitForAcquireSemaphore(ref acquire);
        var index = 0u;
        int result;
        unsafe
        {
            result = VulkanFunctions.AcquireNextImage(VulkanDevice.Device, _swapchain, AcquireTimeout, acquire.Semaphore, 0, &index);
        }

        imageIndex = index;
        if (result is 0 or SuboptimalResult)
        {
            _nextAcquireSemaphore = (semaphoreIndex + 1) % AcquireSemaphoreCount;
        }

        return result;
    }

    private static void WaitForAcquireSemaphore(ref VulkanAcquireSemaphore acquire)
    {
        if (acquire.WaitingTimeline == 0)
        {
            return;
        }

        var timeline = acquire.WaitingTimeline;
        var value = acquire.WaitingValue;
        var waitInfo = new VkSemaphoreWaitInfo
        {
            Type = VkStructureType.SemaphoreWaitInfo,
            SemaphoreCount = 1,
            Semaphores = &timeline,
            Values = &value
        };
        unsafe
        {
            _ = VulkanFunctions.WaitSemaphores(VulkanDevice.Device, &waitInfo, WaitForever);
        }

        acquire.WaitingTimeline = 0;
    }

    private static int Present(ulong waitSemaphore, uint imageIndex)
    {
        var swapchain = _swapchain;
        var presentInfo = new VkPresentInfo
        {
            Type = VkStructureType.PresentInfo,
            WaitSemaphoreCount = 1,
            WaitSemaphores = &waitSemaphore,
            SwapchainCount = 1,
            Swapchains = &swapchain,
            ImageIndices = &imageIndex
        };
        unsafe
        {
            return VulkanFunctions.QueuePresent(VulkanDevice.Queue, &presentInfo);
        }
    }

    private static bool RecreateSwapchain()
    {
        var capabilities = default(VkSurfaceCapabilities);
        unsafe
        {
            if (VulkanFunctions.GetPhysicalDeviceSurfaceCapabilities(VulkanDevice.PhysicalDevice, VulkanDevice.Surface, &capabilities) != 0)
            {
                return false;
            }
        }

        var extent = ChooseExtent(capabilities);
        if (extent.Width == 0 || extent.Height == 0)
        {
            _isSwapchainOutOfDate = true;
            return false;
        }

        WaitIdle();
        var oldSwapchain = _swapchain;
        var swapchainInfo = new VkSwapchainCreateInfo
        {
            Type = VkStructureType.SwapchainCreateInfo,
            Surface = VulkanDevice.Surface,
            MinImageCount = ChooseImageCount(capabilities),
            ImageFormat = ToFormat(_swapchainFormat),
            ImageColorSpace = SrgbNonlinearColorSpace,
            ImageExtent = extent,
            ImageArrayLayers = 1,
            ImageUsage = ColorTargetUsage,
            ImageSharingMode = ExclusiveSharing,
            PreTransform = capabilities.CurrentTransform,
            CompositeAlpha = ChooseCompositeAlpha(capabilities.SupportedCompositeAlpha),
            PresentMode = FifoPresentMode,
            Clipped = 1,
            OldSwapchain = oldSwapchain
        };
        ulong swapchain = 0;
        int result;
        unsafe
        {
            result = VulkanFunctions.CreateSwapchain(VulkanDevice.Device, &swapchainInfo, null, &swapchain);
        }

        DestroySwapchainImages();
        unsafe
        {
            if (oldSwapchain != 0)
            {
                VulkanFunctions.DestroySwapchain(VulkanDevice.Device, oldSwapchain, null);
            }
        }

        _swapchain = swapchain;
        if (result != 0)
        {
            _swapchain = 0;
            Log.Write(LogLevel.Error, "Vulkan couldn't make the window's swapchain: it failed with {0}."u8, result);
            return false;
        }

        _swapchainWidth = extent.Width;
        _swapchainHeight = extent.Height;
        if (!CreateSwapchainImages())
        {
            _isSwapchainOutOfDate = true;
            Log.Write(LogLevel.Error, "Vulkan couldn't prepare the pictures of the window's swapchain."u8);
            return false;
        }

        _isSwapchainOutOfDate = false;
        return true;
    }

    private static VkExtent2D ChooseExtent(in VkSurfaceCapabilities capabilities)
    {
        if (capabilities.CurrentExtent.Width != UndefinedExtent)
        {
            return capabilities.CurrentExtent;
        }

        return new VkExtent2D
        {
            Width = Math.Clamp(_drawableWidth, capabilities.MinImageExtent.Width, capabilities.MaxImageExtent.Width),
            Height = Math.Clamp(_drawableHeight, capabilities.MinImageExtent.Height, capabilities.MaxImageExtent.Height)
        };
    }

    private static uint ChooseImageCount(in VkSurfaceCapabilities capabilities)
    {
        var count = capabilities.MinImageCount + 1;
        if (capabilities.MaxImageCount != 0)
        {
            count = Math.Min(count, capabilities.MaxImageCount);
        }

        return Math.Min(count, MaximumSwapchainImageCount);
    }

    private static uint ChooseCompositeAlpha(uint supported)
    {
        if ((supported & OpaqueCompositeAlpha) != 0)
        {
            return OpaqueCompositeAlpha;
        }

        return supported & (uint)-(int)supported;
    }

    private static bool CreateSwapchainImages()
    {
        Span<ulong> images = stackalloc ulong[MaximumSwapchainImageCount];
        var count = (uint)images.Length;
        int result;
        fixed (ulong* imagesPointer = images)
        {
            unsafe
            {
                result = VulkanFunctions.GetSwapchainImages(VulkanDevice.Device, _swapchain, &count, imagesPointer);
            }
        }

        if (result != 0)
        {
            return false;
        }

        var isCreated = CreateSwapchainCommands((int)count, out var commandPool);
        _swapchainCommandPool = commandPool;
        _swapchainImageCount = (int)count;
        if (!isCreated)
        {
            return false;
        }

        var format = ToFormat(_swapchainFormat);
        for (var i = 0; i < _swapchainImageCount; i++)
        {
            ref var image = ref _swapchainImages[i];
            image.Image = images[i];
            image.View = CreateView(images[i], format, ColorAspect, 1);
            image.PresentSemaphore = CreateBinarySemaphore();
            if (image.View == 0 || image.PresentSemaphore == 0)
            {
                return false;
            }

            RecordLayoutChange(image.PrepareCommands, image.Image, UndefinedLayout, GeneralLayout);
            RecordLayoutChange(image.PresentCommands, image.Image, GeneralLayout, PresentSourceLayout);
        }

        return true;
    }

    private static bool CreateSwapchainCommands(int imageCount, out ulong commandPool)
    {
        var poolInfo = new VkCommandPoolCreateInfo
        {
            Type = VkStructureType.CommandPoolCreateInfo,
            QueueFamilyIndex = VulkanDevice.QueueFamily
        };
        ulong pool = 0;
        Span<nint> commandBuffers = stackalloc nint[MaximumSwapchainImageCount * 2];
        int result;
        fixed (nint* commandBuffersPointer = commandBuffers)
        {
            unsafe
            {
                result = VulkanFunctions.CreateCommandPool(VulkanDevice.Device, &poolInfo, null, &pool);
                if (result == 0)
                {
                    var allocateInfo = new VkCommandBufferAllocateInfo
                    {
                        Type = VkStructureType.CommandBufferAllocateInfo,
                        CommandPool = pool,
                        Level = PrimaryCommands,
                        CommandBufferCount = (uint)imageCount * 2
                    };
                    result = VulkanFunctions.AllocateCommandBuffers(VulkanDevice.Device, &allocateInfo, commandBuffersPointer);
                }
            }
        }

        commandPool = pool;
        for (var i = 0; i < imageCount; i++)
        {
            _swapchainImages[i].PrepareCommands = commandBuffers[i * 2];
            _swapchainImages[i].PresentCommands = commandBuffers[(i * 2) + 1];
        }

        return result == 0;
    }

    private static void RecordLayoutChange(
        nint commands,
        ulong image,
        uint oldLayout,
        uint newLayout)
    {
        var beginInfo = new VkCommandBufferBeginInfo
        {
            Type = VkStructureType.CommandBufferBeginInfo
        };
        var barrier = new VkImageMemoryBarrier2
        {
            Type = VkStructureType.ImageMemoryBarrier2,
            SourceStageMask = AllCommandsStage,
            SourceAccessMask = MemoryWriteAccess,
            DestinationStageMask = AllCommandsStage,
            DestinationAccessMask = MemoryReadAccess | MemoryWriteAccess,
            OldLayout = oldLayout,
            NewLayout = newLayout,
            SourceQueueFamilyIndex = IgnoredQueueFamily,
            DestinationQueueFamilyIndex = IgnoredQueueFamily,
            Image = image,
            SubresourceRange = ToRange(ColorAspect, 1)
        };
        var dependencyInfo = new VkDependencyInfo
        {
            Type = VkStructureType.DependencyInfo,
            ImageMemoryBarrierCount = 1,
            ImageMemoryBarriers = &barrier
        };
        unsafe
        {
            _ = VulkanFunctions.BeginCommandBuffer(commands, &beginInfo);
            VulkanCommands.Barrier(commands, &dependencyInfo);
            _ = VulkanFunctions.EndCommandBuffer(commands);
        }
    }

    private static void DestroySwapchainImages()
    {
        unsafe
        {
            for (var i = 0; i < _swapchainImageCount; i++)
            {
                ref var image = ref _swapchainImages[i];
                if (image.View != 0)
                {
                    VulkanFunctions.DestroyImageView(VulkanDevice.Device, image.View, null);
                }

                if (image.PresentSemaphore != 0)
                {
                    VulkanFunctions.DestroySemaphore(VulkanDevice.Device, image.PresentSemaphore, null);
                }

                image = default;
            }

            if (_swapchainCommandPool != 0)
            {
                VulkanFunctions.DestroyCommandPool(VulkanDevice.Device, _swapchainCommandPool, null);
            }
        }

        _swapchainCommandPool = 0;
        _swapchainImageCount = 0;
    }

    private static ulong CreateBinarySemaphore()
    {
        var semaphoreInfo = new VkSemaphoreCreateInfo
        {
            Type = VkStructureType.SemaphoreCreateInfo
        };
        ulong semaphore = 0;
        unsafe
        {
            return VulkanFunctions.CreateSemaphore(VulkanDevice.Device, &semaphoreInfo, null, &semaphore) == 0 ? semaphore : 0;
        }
    }

    private static VkCommandBufferSubmitInfo ToCommandInfo(nint commandBuffer)
    {
        return new VkCommandBufferSubmitInfo
        {
            Type = VkStructureType.CommandBufferSubmitInfo,
            CommandBuffer = commandBuffer
        };
    }

    private static VkSemaphoreSubmitInfo ToSemaphoreInfo(ulong semaphore, ulong value)
    {
        return new VkSemaphoreSubmitInfo
        {
            Type = VkStructureType.SemaphoreSubmitInfo,
            Semaphore = semaphore,
            Value = value,
            StageMask = AllCommandsStage
        };
    }
}
