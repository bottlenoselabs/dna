// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static class Vulkan
{
    public const uint DeviceLocalMemory = 1;
    public const uint HostVisibleMemory = 2;
    public const uint HostCoherentMemory = 4;
    public const uint NoMemoryType = uint.MaxValue;
    public const uint AnyMemory = 0;

    private const uint Version13 = (1u << 22) | (3u << 12);
    private const int LayerNotPresent = -6;
    private const uint DeviceLocalHeap = 1;
    private const uint EnumeratePortabilityFlag = 1;
    private const uint GraphicsAndComputeQueue = 1 | 2;
    private const uint IntegratedGpu = 1;
    private const uint DiscreteGpu = 2;
    private const int StorageImageWriteWithoutFormat = 32;
    private const int ShaderInt64 = 40;
    private const int ShaderDrawParameters = 11;
    private const int DescriptorIndexing = 9;
    private const int SampledImageUpdateAfterBind = 21;
    private const int StorageImageUpdateAfterBind = 22;
    private const int UpdateUnusedWhilePending = 26;
    private const int PartiallyBound = 27;
    private const int RuntimeDescriptorArray = 29;
    private const int ScalarBlockLayout = 31;
    private const int TimelineSemaphore = 37;
    private const int BufferDeviceAddress = 38;
    private const int Synchronization2 = 9;
    private const int DynamicRendering = 12;
    private const int Maintenance4 = 14;

    private const int GroupInvocationsOffset = 252;
    private const int GroupWidthOffset = 256;
    private const int GroupHeightOffset = 260;


    public static nint Instance { get; private set; }

    public static nint PhysicalDevice { get; private set; }

    public static nint Device { get; private set; }

    public static nint Queue { get; private set; }

    public static uint QueueFamily { get; private set; }

    public static bool IsIntegrated { get; private set; }

    public static int MaximumGroupInvocations { get; private set; }

    public static int MaximumGroupWidth { get; private set; }

    public static int MaximumGroupHeight { get; private set; }

    public static ulong Surface { get; private set; }

    private static ulong Messenger { get; set; }

    public static bool Create(Window window, out Error error)
    {
        error = default;
        if (!VulkanFunctions.LoadGlobal())
        {
            error = new Error(ErrorCode.NotSupported, "This computer has no Vulkan driver."u8);
            return false;
        }

        var hasWindow = window.IsAlive;
        if (!CreateInstance(hasWindow, out error) || (hasWindow && !CreateSurface(window, out error)))
        {
            return false;
        }

        if (!ChoosePhysicalDevice(out error) || !CreateLogicalDevice(out error))
        {
            return false;
        }

        if (!VulkanFunctions.LoadDevice(Device))
        {
            error = new Error(ErrorCode.NotSupported, "The Vulkan driver is missing functions of Vulkan 1.3."u8);
            return false;
        }

        if (hasWindow && !VulkanFunctions.LoadSwapchain(Device))
        {
            error = new Error(ErrorCode.NotSupported, "The Vulkan driver is missing the functions of VK_KHR_swapchain."u8);
            return false;
        }

        nint queue = 0;
        VkPhysicalDeviceProperties properties;
        unsafe
        {
            VulkanFunctions.GetPhysicalDeviceProperties(PhysicalDevice, &properties);
            VulkanFunctions.GetDeviceQueue(Device, QueueFamily, 0, &queue);
        }

        Queue = queue;
        IsIntegrated = properties.DeviceType == IntegratedGpu;
        ReadOnlySpan<byte> limits = properties.Rest;
        MaximumGroupInvocations = (int)BinaryPrimitives.ReadUInt32LittleEndian(limits[GroupInvocationsOffset..]);
        MaximumGroupWidth = (int)BinaryPrimitives.ReadUInt32LittleEndian(limits[GroupWidthOffset..]);
        MaximumGroupHeight = (int)BinaryPrimitives.ReadUInt32LittleEndian(limits[GroupHeightOffset..]);
        return true;
    }

    public static void Destroy()
    {
        unsafe
        {
            if (Device != 0)
            {
                VulkanFunctions.DestroyDevice(Device, null);
            }

            if (Surface != 0)
            {
                VulkanFunctions.DestroySurface(Instance, Surface, null);
            }

            if (Messenger != 0)
            {
                var destroyMessenger = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLoader.GetFunction(Instance, "vkDestroyDebugUtilsMessengerEXT"u8);
                destroyMessenger(Instance, Messenger, null);
            }

            if (Instance != 0)
            {
                VulkanFunctions.DestroyInstance(Instance, null);
            }
        }

        Device = 0;
        Queue = 0;
        Surface = 0;
        Messenger = 0;
        PhysicalDevice = 0;
        Instance = 0;
        QueueFamily = 0;
        IsIntegrated = false;
        MaximumGroupInvocations = 0;
        MaximumGroupWidth = 0;
        MaximumGroupHeight = 0;
    }

    public static uint FindMemoryType(
        uint typeBits,
        uint required,
        uint avoided)
    {
        GetMemoryProperties(out var memoryProperties);
        for (var i = 0u; i < memoryProperties.MemoryTypeCount; i++)
        {
            var flags = memoryProperties.MemoryTypes[(int)i].PropertyFlags;
            if ((typeBits & (1u << (int)i)) != 0 && (flags & required) == required && (flags & avoided) == 0)
            {
                return i;
            }
        }

        return NoMemoryType;
    }

    public static long GetDeviceMemorySize()
    {
        GetMemoryProperties(out var memoryProperties);
        var largest = 0L;
        for (var i = 0; i < (int)memoryProperties.MemoryHeapCount; i++)
        {
            ref readonly var heap = ref memoryProperties.MemoryHeaps[i];
            if ((heap.Flags & DeviceLocalHeap) != 0)
            {
                largest = Math.Max(largest, (long)heap.Size);
            }
        }

        return largest;
    }

    private static void GetMemoryProperties(out VkPhysicalDeviceMemoryProperties memoryProperties)
    {
        fixed (VkPhysicalDeviceMemoryProperties* address = &memoryProperties)
        {
            unsafe
            {
                VulkanFunctions.GetPhysicalDeviceMemoryProperties(PhysicalDevice, address);
            }
        }
    }

    private static bool CreateInstance(bool hasWindow, out Error error)
    {
        if (hasWindow && (!HasInstanceExtension("VK_KHR_surface"u8) || !HasInstanceExtension(GetSurfaceExtension())))
        {
            error = new Error(ErrorCode.NotSupported, "Vulkan can't show images in a window here: its driver has no surfaces for windows."u8);
            return false;
        }

        var hasPortability = HasInstanceExtension("VK_KHR_portability_enumeration"u8);
        var isValidated = Checks.IsEnabled && HasLayer("VK_LAYER_KHRONOS_validation"u8) && HasInstanceExtension("VK_EXT_debug_utils"u8);
        var result = CreateInstance(hasPortability, isValidated, hasWindow);
        if (result == LayerNotPresent && isValidated)
        {
            Log.Write(LogLevel.Warning, "Vulkan's validation layer is installed, but it couldn't be turned on: the GPU runs without it."u8);
            result = CreateInstance(hasPortability, false, hasWindow);
        }

        if (result != 0)
        {
            error = Error.Create(ErrorCode.NotSupported, "Vulkan 1.3 isn't supported here: creating an instance failed with {0}."u8, result);
            return false;
        }

        if (!VulkanFunctions.LoadInstance(Instance))
        {
            error = new Error(ErrorCode.NotSupported, "The Vulkan driver is missing functions of Vulkan 1.3."u8);
            return false;
        }

        error = default;
        return true;
    }

    private static int CreateInstance(
        bool hasPortability,
        bool isValidated,
        bool hasWindow)
    {
        Span<nint> extensions = stackalloc nint[4];
        var extensionCount = 0;
        Span<nint> layers = stackalloc nint[1];
        var layerCount = 0;
        fixed (byte* portability = "VK_KHR_portability_enumeration"u8)
        fixed (byte* debugUtils = "VK_EXT_debug_utils"u8)
        fixed (byte* surface = "VK_KHR_surface"u8)
        fixed (byte* platformSurface = GetSurfaceExtension())
        fixed (byte* validation = "VK_LAYER_KHRONOS_validation"u8)
        fixed (byte* name = "DNA"u8)
        fixed (nint* extensionsPointer = extensions)
        fixed (nint* layersPointer = layers)
        {
            if (hasPortability)
            {
                extensions[extensionCount++] = (nint)portability;
            }

            if (isValidated)
            {
                extensions[extensionCount++] = (nint)debugUtils;
                layers[layerCount++] = (nint)validation;
            }

            if (hasWindow)
            {
                extensions[extensionCount++] = (nint)surface;
                extensions[extensionCount++] = (nint)platformSurface;
            }

            var applicationInfo = new VkApplicationInfo
            {
                Type = VkStructureType.ApplicationInfo,
                ApplicationName = name,
                EngineName = name,
                ApiVersion = Version13
            };
            var messengerInfo = new VkDebugUtilsMessengerCreateInfo
            {
                Type = VkStructureType.DebugUtilsMessengerCreateInfo,
                MessageSeverity = VulkanValidation.WarningSeverity | VulkanValidation.ErrorSeverity,
                MessageType = VulkanValidation.GeneralMessages | VulkanValidation.ValidationMessages,
                UserCallback = &VulkanValidation.Report
            };
            var instanceInfo = new VkInstanceCreateInfo
            {
                Type = VkStructureType.InstanceCreateInfo,
                Next = isValidated ? &messengerInfo : null,
                Flags = hasPortability ? EnumeratePortabilityFlag : 0,
                ApplicationInfo = &applicationInfo,
                EnabledLayerCount = (uint)layerCount,
                EnabledLayerNames = (byte**)layersPointer,
                EnabledExtensionCount = (uint)extensionCount,
                EnabledExtensionNames = (byte**)extensionsPointer
            };
            nint instance = 0;
            unsafe
            {
                var result = VulkanFunctions.CreateInstance(&instanceInfo, null, &instance);
                if (result != 0)
                {
                    return result;
                }
            }

            Instance = instance;
            if (isValidated)
            {
                CreateMessenger(messengerInfo);
            }
        }

        return 0;
    }

    private static ReadOnlySpan<byte> GetSurfaceExtension()
    {
        return TargetPlatform.IsWindows ? "VK_KHR_win32_surface"u8 : "VK_EXT_metal_surface"u8;
    }

    private static bool CreateSurface(Window window, out Error error)
    {
        error = default;
        if (!VulkanFunctions.LoadSurface(Instance))
        {
            error = new Error(ErrorCode.NotSupported, "The Vulkan driver is missing the functions of VK_KHR_surface."u8);
            return false;
        }

        var result = TargetPlatform.IsWindows ? CreateWindowsSurface(window, out var surface) : CreateMetalSurface(window, out surface);
        if (result != 0)
        {
            error = Error.Create(ErrorCode.NativeFunctionFailed, "Vulkan couldn't make a surface for the window: it failed with {0}."u8, result);
            return false;
        }

        Surface = surface;
        return true;
    }

    [SupportedOSPlatform("windows")]
    private static int CreateWindowsSurface(Window window, out ulong surface)
    {
        var surfaceInfo = new VkWin32SurfaceCreateInfo
        {
            Type = VkStructureType.Win32SurfaceCreateInfo,
            Instance = Win32.ModuleHandle,
            Window = window.Handle
        };
        ulong created = 0;
        unsafe
        {
            var result = VulkanFunctions.CreateWin32Surface(Instance, &surfaceInfo, null, &created);
            surface = created;
            return result;
        }
    }

    private static int CreateMetalSurface(Window window, out ulong surface)
    {
        var surfaceInfo = new VkMetalSurfaceCreateInfo
        {
            Type = VkStructureType.MetalSurfaceCreateInfo,
            Layer = window.Layer
        };
        ulong created = 0;
        unsafe
        {
            var result = VulkanFunctions.CreateMetalSurface(Instance, &surfaceInfo, null, &created);
            surface = created;
            return result;
        }
    }

    private static void CreateMessenger(in VkDebugUtilsMessengerCreateInfo messengerInfo)
    {
        var createMessenger = (delegate* unmanaged<nint, VkDebugUtilsMessengerCreateInfo*, void*, ulong*, int>)VulkanLoader.GetFunction(Instance, "vkCreateDebugUtilsMessengerEXT"u8);
        if (createMessenger == null)
        {
            return;
        }

        ulong messenger = 0;
        fixed (VkDebugUtilsMessengerCreateInfo* info = &messengerInfo)
        {
            unsafe
            {
                _ = createMessenger(Instance, info, null, &messenger);
            }
        }

        Messenger = messenger;
    }

    private static bool ChoosePhysicalDevice(out Error error)
    {
        error = default;
        const int maximumCount = 16;
        Span<nint> devices = stackalloc nint[maximumCount];
        var count = (uint)maximumCount;
        fixed (nint* devicesPointer = devices)
        {
            unsafe
            {
                _ = VulkanFunctions.EnumeratePhysicalDevices(Instance, &count, devicesPointer);
            }
        }

        var bestScore = 0;
        var bestDescriptorCount = 0u;
        for (var i = 0; i < count; i++)
        {
            var score = ScorePhysicalDevice(devices[i], out var queueFamily, out var descriptorCount);
            var isBetter = score > bestScore || (score > 0 && score == bestScore && descriptorCount > bestDescriptorCount);
            if (isBetter)
            {
                bestScore = score;
                bestDescriptorCount = descriptorCount;
                PhysicalDevice = devices[i];
                QueueFamily = queueFamily;
            }
        }

        if (PhysicalDevice == 0)
        {
            error = new Error(ErrorCode.NotSupported, "This computer has no GPU with Vulkan 1.3 and the features DNA needs."u8);
            return false;
        }

        return true;
    }

    private static int ScorePhysicalDevice(
        nint physicalDevice,
        out uint queueFamily,
        out uint descriptorCount)
    {
        queueFamily = 0;
        var maintenance3 = new VkPhysicalDeviceMaintenance3Properties
        {
            Type = VkStructureType.PhysicalDeviceMaintenance3Properties
        };
        var properties = new VkPhysicalDeviceProperties2
        {
            Type = VkStructureType.PhysicalDeviceProperties2,
            Next = &maintenance3
        };
        unsafe
        {
            VulkanFunctions.GetPhysicalDeviceProperties2(physicalDevice, &properties);
        }

        descriptorCount = maintenance3.MaxPerSetDescriptors;
        if (properties.Properties.ApiVersion < Version13 || !FindQueueFamily(physicalDevice, out queueFamily))
        {
            return 0;
        }

        if (Surface != 0 && !HasDeviceExtension(physicalDevice, "VK_KHR_swapchain"u8))
        {
            return 0;
        }

        var features = default(VkPhysicalDeviceFeatures2);
        var features11 = default(VkPhysicalDeviceVulkan11Features);
        var features12 = default(VkPhysicalDeviceVulkan12Features);
        var features13 = default(VkPhysicalDeviceVulkan13Features);
        ChainFeatures(ref features, ref features11, ref features12, ref features13);
        unsafe
        {
            VulkanFunctions.GetPhysicalDeviceFeatures2(physicalDevice, &features);
        }

        var required = default(VkPhysicalDeviceFeatures2);
        var required11 = default(VkPhysicalDeviceVulkan11Features);
        var required12 = default(VkPhysicalDeviceVulkan12Features);
        var required13 = default(VkPhysicalDeviceVulkan13Features);
        SetRequiredFeatures(ref required, ref required11, ref required12, ref required13);
        if (!HasAll(features.Features, required.Features) ||
            !HasAll(features11.Features, required11.Features) ||
            !HasAll(features12.Features, required12.Features) ||
            !HasAll(features13.Features, required13.Features))
        {
            return 0;
        }

        return properties.Properties.DeviceType switch
        {
            DiscreteGpu => 3,
            IntegratedGpu => 2,
            _ => 1
        };
    }

    private static bool FindQueueFamily(nint physicalDevice, out uint queueFamily)
    {
        queueFamily = 0;
        const int maximumCount = 16;
        Span<VkQueueFamilyProperties> families = stackalloc VkQueueFamilyProperties[maximumCount];
        var count = 0u;
        fixed (VkQueueFamilyProperties* familiesPointer = families)
        {
            unsafe
            {
                VulkanFunctions.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, &count, null);
                count = Math.Min(count, maximumCount);
                VulkanFunctions.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, &count, familiesPointer);
            }
        }

        for (var i = 0; i < count; i++)
        {
            if ((families[i].QueueFlags & GraphicsAndComputeQueue) == GraphicsAndComputeQueue && CanPresent(physicalDevice, (uint)i))
            {
                queueFamily = (uint)i;
                return true;
            }
        }

        return false;
    }

    private static bool CanPresent(nint physicalDevice, uint queueFamily)
    {
        if (Surface == 0)
        {
            return true;
        }

        return ReadPresentSupport(physicalDevice, queueFamily) != 0;
    }

    private static uint ReadPresentSupport(nint physicalDevice, uint queueFamily)
    {
        var isSupported = 0u;
        unsafe
        {
            var result = VulkanFunctions.GetPhysicalDeviceSurfaceSupport(physicalDevice, queueFamily, Surface, &isSupported);
            return result == 0 ? isSupported : 0;
        }
    }

    private static bool CreateLogicalDevice(out Error error)
    {
        error = default;
        var features = default(VkPhysicalDeviceFeatures2);
        var features11 = default(VkPhysicalDeviceVulkan11Features);
        var features12 = default(VkPhysicalDeviceVulkan12Features);
        var features13 = default(VkPhysicalDeviceVulkan13Features);
        ChainFeatures(ref features, ref features11, ref features12, ref features13);
        SetRequiredFeatures(ref features, ref features11, ref features12, ref features13);
        var priority = 1f;
        var queueInfo = new VkDeviceQueueCreateInfo
        {
            Type = VkStructureType.DeviceQueueCreateInfo,
            QueueFamilyIndex = QueueFamily,
            QueueCount = 1,
            QueuePriorities = &priority
        };
        fixed (byte* swapchain = "VK_KHR_swapchain"u8)
        {
            var extension = (nint)swapchain;
            var deviceInfo = new VkDeviceCreateInfo
            {
                Type = VkStructureType.DeviceCreateInfo,
                Next = &features,
                QueueCreateInfoCount = 1,
                QueueCreateInfos = &queueInfo,
                EnabledExtensionCount = Surface != 0 ? 1u : 0u,
                EnabledExtensionNames = (byte**)&extension
            };
            nint device = 0;
            unsafe
            {
                var result = VulkanFunctions.CreateDevice(PhysicalDevice, &deviceInfo, null, &device);
                if (result != 0)
                {
                    error = Error.Create(ErrorCode.NativeFunctionFailed, "Vulkan couldn't create a device: it failed with {0}."u8, result);
                    return false;
                }
            }

            Device = device;
        }

        return true;
    }

    private static void ChainFeatures(
        ref VkPhysicalDeviceFeatures2 features,
        ref VkPhysicalDeviceVulkan11Features features11,
        ref VkPhysicalDeviceVulkan12Features features12,
        ref VkPhysicalDeviceVulkan13Features features13)
    {
        features.Type = VkStructureType.PhysicalDeviceFeatures2;
        features11.Type = VkStructureType.PhysicalDeviceVulkan11Features;
        features12.Type = VkStructureType.PhysicalDeviceVulkan12Features;
        features13.Type = VkStructureType.PhysicalDeviceVulkan13Features;
        unsafe
        {
            features.Next = Unsafe.AsPointer(ref features11);
            features11.Next = Unsafe.AsPointer(ref features12);
            features12.Next = Unsafe.AsPointer(ref features13);
        }
    }

    private static void SetRequiredFeatures(
        ref VkPhysicalDeviceFeatures2 features,
        ref VkPhysicalDeviceVulkan11Features features11,
        ref VkPhysicalDeviceVulkan12Features features12,
        ref VkPhysicalDeviceVulkan13Features features13)
    {
        features.Features[StorageImageWriteWithoutFormat] = 1;
        features.Features[ShaderInt64] = 1;
        features11.Features[ShaderDrawParameters] = 1;
        features12.Features[DescriptorIndexing] = 1;
        features12.Features[SampledImageUpdateAfterBind] = 1;
        features12.Features[StorageImageUpdateAfterBind] = 1;
        features12.Features[UpdateUnusedWhilePending] = 1;
        features12.Features[PartiallyBound] = 1;
        features12.Features[RuntimeDescriptorArray] = 1;
        features12.Features[ScalarBlockLayout] = 1;
        features12.Features[TimelineSemaphore] = 1;
        features12.Features[BufferDeviceAddress] = 1;
        features13.Features[Synchronization2] = 1;
        features13.Features[DynamicRendering] = 1;
        features13.Features[Maintenance4] = 1;
    }

    private static bool HasAll(ReadOnlySpan<uint> supported, ReadOnlySpan<uint> required)
    {
        for (var i = 0; i < required.Length; i++)
        {
            if (required[i] != 0 && supported[i] == 0)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasLayer(ReadOnlySpan<byte> name)
    {
        var count = CountLayers();

        if (count == 0)
        {
            return false;
        }

        var block = Memory.Allocator.Allocate<VkLayerProperties>((int)count);
        var layers = block.AsSpan<VkLayerProperties>();
        fixed (VkLayerProperties* layersPointer = layers)
        {
            unsafe
            {
                _ = VulkanFunctions.EnumerateInstanceLayerProperties(&count, layersPointer);
            }
        }

        var isFound = false;
        for (var i = 0; i < (int)count && !isFound; i++)
        {
            isFound = IsName(layers[i].LayerName, name);
        }

        Memory.Allocator.Free(block);
        return isFound;
    }

    private static bool HasInstanceExtension(ReadOnlySpan<byte> name)
    {
        var count = CountInstanceExtensions();

        if (count == 0)
        {
            return false;
        }

        var block = Memory.Allocator.Allocate<VkExtensionProperties>((int)count);
        var extensions = block.AsSpan<VkExtensionProperties>();
        fixed (VkExtensionProperties* extensionsPointer = extensions)
        {
            unsafe
            {
                _ = VulkanFunctions.EnumerateInstanceExtensionProperties(null, &count, extensionsPointer);
            }
        }

        var isFound = HasExtension(extensions[..(int)count], name);
        Memory.Allocator.Free(block);
        return isFound;
    }

    private static bool HasDeviceExtension(nint physicalDevice, ReadOnlySpan<byte> name)
    {
        var count = CountDeviceExtensions(physicalDevice);

        if (count == 0)
        {
            return false;
        }

        var block = Memory.Allocator.Allocate<VkExtensionProperties>((int)count);
        var extensions = block.AsSpan<VkExtensionProperties>();
        fixed (VkExtensionProperties* extensionsPointer = extensions)
        {
            unsafe
            {
                _ = VulkanFunctions.EnumerateDeviceExtensionProperties(physicalDevice, null, &count, extensionsPointer);
            }
        }

        var isFound = HasExtension(extensions[..(int)count], name);
        Memory.Allocator.Free(block);
        return isFound;
    }

    private static uint CountDeviceExtensions(nint physicalDevice)
    {
        var count = 0u;
        unsafe
        {
            _ = VulkanFunctions.EnumerateDeviceExtensionProperties(physicalDevice, null, &count, null);
        }

        return count;
    }

    private static uint CountLayers()
    {
        var count = 0u;
        unsafe
        {
            _ = VulkanFunctions.EnumerateInstanceLayerProperties(&count, null);
        }

        return count;
    }

    private static uint CountInstanceExtensions()
    {
        var count = 0u;
        unsafe
        {
            _ = VulkanFunctions.EnumerateInstanceExtensionProperties(null, &count, null);
        }

        return count;
    }

    private static bool HasExtension(ReadOnlySpan<VkExtensionProperties> extensions, ReadOnlySpan<byte> name)
    {
        foreach (ref readonly var extension in extensions)
        {
            if (IsName(extension.ExtensionName, name))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsName(in VkName name, ReadOnlySpan<byte> expected)
    {
        ReadOnlySpan<byte> bytes = name;
        var length = bytes.IndexOf((byte)0);
        return bytes[..(length < 0 ? bytes.Length : length)].SequenceEqual(expected);
    }
}
