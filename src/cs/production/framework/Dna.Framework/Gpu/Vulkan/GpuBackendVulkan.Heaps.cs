// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class GpuBackendVulkan
{
    private const uint StorageBufferUsage = 0x20;
    private const uint IndexBufferUsage = 0x40;
    private const uint DeviceAddressUsage = 0x20000;
    private const uint DeviceAddressMemory = 2;

    public static Result CreateHeap(ref GpuHeapState state)
    {
        if (!CreateBuffer(state.Size, StorageBufferUsage | IndexBufferUsage | TransferSourceUsage | TransferDestinationUsage | DeviceAddressUsage, out state.VulkanBuffer, out state.Memory, out var address))
        {
            return new Error(ErrorCode.OutOfMemory, "The GPU has no memory left for a heap of that size."u8);
        }

        state.CpuAddress = (byte*)address;
        var addressInfo = new VkBufferDeviceAddressInfo
        {
            Type = VkStructureType.BufferDeviceAddressInfo,
            Buffer = state.VulkanBuffer
        };
        unsafe
        {
            state.GpuAddress = VulkanFunctions.GetBufferDeviceAddress(Vulkan.Device, &addressInfo);
        }

        return Result.Success;
    }

    public static void DestroyHeap(in GpuHeapState state)
    {
        DestroyBuffer(state.VulkanBuffer, state.Memory);
    }

    private static bool CreateBuffer(
        long size,
        uint usage,
        out ulong buffer,
        out ulong memory,
        out void* address)
    {
        buffer = 0;
        memory = 0;
        address = null;
        var device = Vulkan.Device;
        var bufferInfo = new VkBufferCreateInfo
        {
            Type = VkStructureType.BufferCreateInfo,
            Size = (ulong)size,
            Usage = usage
        };
        ulong createdBuffer = 0;
        VkMemoryRequirements requirements;
        unsafe
        {
            if (VulkanFunctions.CreateBuffer(device, &bufferInfo, null, &createdBuffer) != 0)
            {
                return false;
            }

            VulkanFunctions.GetBufferMemoryRequirements(device, createdBuffer, &requirements);
        }

        buffer = createdBuffer;
        var hostMemory = Vulkan.HostVisibleMemory | Vulkan.HostCoherentMemory;
        memory = AllocateMemory(requirements, hostMemory | Vulkan.DeviceLocalMemory, Vulkan.AnyMemory, true);
        if (memory == 0)
        {
            memory = AllocateMemory(requirements, hostMemory, Vulkan.DeviceLocalMemory, true);
        }

        void* mapped = null;
        unsafe
        {
            var isMapped = memory != 0 &&
                VulkanFunctions.BindBufferMemory(device, createdBuffer, memory, 0) == 0 &&
                VulkanFunctions.MapMemory(device, memory, 0, ulong.MaxValue, 0, &mapped) == 0;
            if (!isMapped)
            {
                DestroyBuffer(buffer, memory);
                buffer = 0;
                memory = 0;
                return false;
            }
        }

        address = mapped;
        return true;
    }

    private static void DestroyBuffer(ulong buffer, ulong memory)
    {
        unsafe
        {
            VulkanFunctions.DestroyBuffer(Vulkan.Device, buffer, null);
            VulkanFunctions.FreeMemory(Vulkan.Device, memory, null);
        }
    }

    private static ulong AllocateMemory(
        in VkMemoryRequirements requirements,
        uint required,
        uint avoided,
        bool hasAddress)
    {
        var memoryType = Vulkan.FindMemoryType(requirements.MemoryTypeBits, required, avoided);
        if (memoryType == Vulkan.NoMemoryType)
        {
            return 0;
        }

        var flagsInfo = new VkMemoryAllocateFlagsInfo
        {
            Type = VkStructureType.MemoryAllocateFlagsInfo,
            Flags = DeviceAddressMemory
        };
        var allocateInfo = new VkMemoryAllocateInfo
        {
            Type = VkStructureType.MemoryAllocateInfo,
            Next = hasAddress ? &flagsInfo : null,
            AllocationSize = requirements.Size,
            MemoryTypeIndex = memoryType
        };
        ulong memory = 0;
        unsafe
        {
            return VulkanFunctions.AllocateMemory(Vulkan.Device, &allocateInfo, null, &memory) == 0 ? memory : 0;
        }
    }

    private static bool FindHeap(
        ulong address,
        out ulong buffer,
        out ulong offset)
    {
        foreach (var entry in GpuDevice.Heaps)
        {
            ref var heap = ref entry.Value;
            if (address >= heap.GpuAddress && address < heap.GpuAddress + (ulong)heap.Size)
            {
                buffer = heap.VulkanBuffer;
                offset = address - heap.GpuAddress;
                return true;
            }
        }

        buffer = 0;
        offset = 0;
        return false;
    }
}
