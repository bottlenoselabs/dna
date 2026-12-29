// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    public const GpuApi Api = GpuApi.Vulkan;

    private const int MaximumNameLength = 127;
    private const uint TextureBinding = 1;
    private const uint WritableTextureBinding = 2;
    private const uint TextureDescriptor = 2;
    private const uint WritableTextureDescriptor = 3;
    private const uint TransferSourceUsage = 0x1;
    private const uint TransferDestinationUsage = 0x2;
    private const uint ColorTargetUsage = 0x10;
    private const uint FormatDepth32Float = 126;
    private const uint UndefinedLayout = 0;
    private const uint GeneralLayout = 1;
    private const uint ColorAspect = 1;
    private const uint OneSample = 1;
    private const uint IgnoredQueueFamily = uint.MaxValue;
    private const ulong AllCommandsStage = 0x10000;
    private const ulong MemoryReadAccess = 0x8000;
    private const ulong MemoryWriteAccess = 0x10000;
    private const uint CompareAlways = 7;
    private const uint FilterLinear = 1;
    private const uint PrimaryCommands = 0;
    private const ulong WaitForever = ulong.MaxValue;

    private static int _samplerCount;
    private static int _textureCount;
    private static ulong _descriptorSetLayout;
    private static ulong _descriptorPool;
    private static ulong _descriptorSet;
    private static ulong _pipelineLayout;
    private static ulong _immediatePool;
    private static nint _immediateCommands;
    private static VulkanSlots _textureSlots;
    private static VulkanSlots _samplerSlots;
    private static MemoryLock _queueLock;
    private static MemoryLock _descriptorLock;

    public static bool Has(GpuApi api)
    {
        return api == Api;
    }

    public static Result Initialize(in GpuOptions options)
    {
        if (!Vulkan.Create(options.Window, out var error) || !CreateDescriptors(out error) || !CreateImmediateCommands(out error))
        {
            return Result.FromError(error);
        }

        if (options.Window.IsAlive && !InitializeSwapchain(options.Window, options.SwapchainFormat, out error))
        {
            return Result.FromError(error);
        }

        if (!_textureSlots.Initialize(Memory.Allocator, _textureCount) ||
            !_samplerSlots.Initialize(Memory.Allocator, _samplerCount))
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to keep track of the GPU's textures and samplers."u8);
        }

        return Result.Success;
    }

    public static void Shutdown()
    {
        var device = Vulkan.Device;
        if (device != 0)
        {
            WaitIdle();
            ShutdownSwapchain();
            unsafe
            {
                VulkanFunctions.DestroyCommandPool(device, _immediatePool, null);
                VulkanFunctions.DestroyPipelineLayout(device, _pipelineLayout, null);
                VulkanFunctions.DestroyDescriptorPool(device, _descriptorPool, null);
                VulkanFunctions.DestroyDescriptorSetLayout(device, _descriptorSetLayout, null);
            }
        }

        Vulkan.Destroy();
        _textureSlots.Destroy();
        _samplerSlots.Destroy();
        _immediatePool = 0;
        _immediateCommands = 0;
        _pipelineLayout = 0;
        _descriptorSet = 0;
        _descriptorPool = 0;
        _descriptorSetLayout = 0;
    }

    public static void WaitIdle()
    {
        if (Vulkan.Queue == 0)
        {
            return;
        }

        _queueLock.Enter();
        unsafe
        {
            _ = VulkanFunctions.QueueWaitIdle(Vulkan.Queue);
        }

        _queueLock.Exit();
    }

    public static long ReadMemoryBudget(ref GpuMemoryState state)
    {
        if (Vulkan.Device == 0)
        {
            return 0;
        }

        state.IsUnified = Vulkan.IsIntegrated ? 1 : 0;
        return Vulkan.GetDeviceMemorySize();
    }

    public static long GetUsedMemory(in GpuMemoryState state)
    {
        return 0;
    }

    private static bool Terminate(StringSpan name, Span<byte> terminated)
    {
        if (name.Length > MaximumNameLength)
        {
            return false;
        }

        name.AsUtf8().CopyTo(terminated);
        terminated[name.Length] = 0;
        return true;
    }
}
