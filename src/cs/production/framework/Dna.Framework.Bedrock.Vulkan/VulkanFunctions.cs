// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class VulkanFunctions
{
    public static delegate* unmanaged<VkInstanceCreateInfo*, void*, nint*, int> CreateInstance;

    public static delegate* unmanaged<uint*, VkLayerProperties*, int> EnumerateInstanceLayerProperties;

    public static delegate* unmanaged<byte*, uint*, VkExtensionProperties*, int> EnumerateInstanceExtensionProperties;

    public static delegate* unmanaged<nint, void*, void> DestroyInstance;

    public static delegate* unmanaged<nint, uint*, nint*, int> EnumeratePhysicalDevices;

    public static delegate* unmanaged<nint, VkPhysicalDeviceProperties*, void> GetPhysicalDeviceProperties;

    public static delegate* unmanaged<nint, VkPhysicalDeviceFeatures2*, void> GetPhysicalDeviceFeatures2;

    public static delegate* unmanaged<nint, VkPhysicalDeviceProperties2*, void> GetPhysicalDeviceProperties2;

    public static delegate* unmanaged<nint, uint*, VkQueueFamilyProperties*, void> GetPhysicalDeviceQueueFamilyProperties;

    public static delegate* unmanaged<nint, VkPhysicalDeviceMemoryProperties*, void> GetPhysicalDeviceMemoryProperties;

    public static delegate* unmanaged<nint, byte*, uint*, VkExtensionProperties*, int> EnumerateDeviceExtensionProperties;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroySurface;

    public static delegate* unmanaged<nint, uint, ulong, uint*, int> GetPhysicalDeviceSurfaceSupport;

    public static delegate* unmanaged<nint, ulong, VkSurfaceCapabilities*, int> GetPhysicalDeviceSurfaceCapabilities;

    public static delegate* unmanaged<nint, ulong, uint*, VkSurfaceFormat*, int> GetPhysicalDeviceSurfaceFormats;

    public static delegate* unmanaged<nint, VkWin32SurfaceCreateInfo*, void*, ulong*, int> CreateWin32Surface;

    public static delegate* unmanaged<nint, VkSwapchainCreateInfo*, void*, ulong*, int> CreateSwapchain;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroySwapchain;

    public static delegate* unmanaged<nint, ulong, uint*, ulong*, int> GetSwapchainImages;

    public static delegate* unmanaged<nint, ulong, ulong, ulong, ulong, uint*, int> AcquireNextImage;

    public static delegate* unmanaged<nint, VkPresentInfo*, int> QueuePresent;

    public static delegate* unmanaged<nint, VkDeviceCreateInfo*, void*, nint*, int> CreateDevice;

    public static delegate* unmanaged<nint, byte*, nint> GetDeviceProcAddr;

    public static delegate* unmanaged<nint, void*, void> DestroyDevice;

    public static delegate* unmanaged<nint, uint, uint, nint*, void> GetDeviceQueue;

    public static delegate* unmanaged<nint, int> QueueWaitIdle;

    public static delegate* unmanaged<nint, VkBufferCreateInfo*, void*, ulong*, int> CreateBuffer;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyBuffer;

    public static delegate* unmanaged<nint, ulong, VkMemoryRequirements*, void> GetBufferMemoryRequirements;

    public static delegate* unmanaged<nint, VkMemoryAllocateInfo*, void*, ulong*, int> AllocateMemory;

    public static delegate* unmanaged<nint, ulong, void*, void> FreeMemory;

    public static delegate* unmanaged<nint, ulong, ulong, ulong, int> BindBufferMemory;

    public static delegate* unmanaged<nint, ulong, ulong, ulong, uint, void**, int> MapMemory;

    public static delegate* unmanaged<nint, VkBufferDeviceAddressInfo*, ulong> GetBufferDeviceAddress;

    public static delegate* unmanaged<nint, VkImageCreateInfo*, void*, ulong*, int> CreateImage;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyImage;

    public static delegate* unmanaged<nint, ulong, VkMemoryRequirements*, void> GetImageMemoryRequirements;

    public static delegate* unmanaged<nint, ulong, ulong, ulong, int> BindImageMemory;

    public static delegate* unmanaged<nint, VkImageViewCreateInfo*, void*, ulong*, int> CreateImageView;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyImageView;

    public static delegate* unmanaged<nint, VkSamplerCreateInfo*, void*, ulong*, int> CreateSampler;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroySampler;

    public static delegate* unmanaged<nint, VkDescriptorSetLayoutCreateInfo*, VkDescriptorSetLayoutSupport*, void> GetDescriptorSetLayoutSupport;

    public static delegate* unmanaged<nint, VkDescriptorSetLayoutCreateInfo*, void*, ulong*, int> CreateDescriptorSetLayout;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyDescriptorSetLayout;

    public static delegate* unmanaged<nint, VkDescriptorPoolCreateInfo*, void*, ulong*, int> CreateDescriptorPool;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyDescriptorPool;

    public static delegate* unmanaged<nint, VkDescriptorSetAllocateInfo*, ulong*, int> AllocateDescriptorSets;

    public static delegate* unmanaged<nint, uint, VkWriteDescriptorSet*, uint, void*, void> UpdateDescriptorSets;

    public static delegate* unmanaged<nint, VkPipelineLayoutCreateInfo*, void*, ulong*, int> CreatePipelineLayout;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyPipelineLayout;

    public static delegate* unmanaged<nint, VkShaderModuleCreateInfo*, void*, ulong*, int> CreateShaderModule;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyShaderModule;

    public static delegate* unmanaged<nint, ulong, uint, VkGraphicsPipelineCreateInfo*, void*, ulong*, int> CreateGraphicsPipelines;

    public static delegate* unmanaged<nint, ulong, uint, VkComputePipelineCreateInfo*, void*, ulong*, int> CreateComputePipelines;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyPipeline;

    public static delegate* unmanaged<nint, VkSemaphoreCreateInfo*, void*, ulong*, int> CreateSemaphore;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroySemaphore;

    public static delegate* unmanaged<nint, ulong, ulong*, int> GetSemaphoreCounterValue;

    public static delegate* unmanaged<nint, VkSemaphoreWaitInfo*, ulong, int> WaitSemaphores;

    public static delegate* unmanaged<nint, VkCommandPoolCreateInfo*, void*, ulong*, int> CreateCommandPool;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyCommandPool;

    public static delegate* unmanaged<nint, ulong, uint, int> ResetCommandPool;

    public static delegate* unmanaged<nint, VkCommandBufferAllocateInfo*, nint*, int> AllocateCommandBuffers;

    public static delegate* unmanaged<nint, VkCommandBufferBeginInfo*, int> BeginCommandBuffer;

    public static delegate* unmanaged<nint, int> EndCommandBuffer;

    public static delegate* unmanaged<nint, uint, VkSubmitInfo2*, ulong, int> QueueSubmit2;

    public static delegate* unmanaged<nint, VkDependencyInfo*, void> CmdPipelineBarrier2;

    public static delegate* unmanaged<nint, VkRenderingInfo*, void> CmdBeginRendering;

    public static delegate* unmanaged<nint, void> CmdEndRendering;

    public static delegate* unmanaged<nint, uint, ulong, void> CmdBindPipeline;

    public static delegate* unmanaged<nint, uint, ulong, uint, uint, ulong*, uint, uint*, void> CmdBindDescriptorSets;

    public static delegate* unmanaged<nint, ulong, uint, uint, uint, void*, void> CmdPushConstants;

    public static delegate* unmanaged<nint, uint, uint, VkViewport*, void> CmdSetViewport;

    public static delegate* unmanaged<nint, uint, uint, VkRect2D*, void> CmdSetScissor;

    public static delegate* unmanaged<nint, uint, uint, uint, uint, void> CmdDraw;

    public static delegate* unmanaged<nint, uint, uint, uint, int, uint, void> CmdDrawIndexed;

    public static delegate* unmanaged<nint, ulong, ulong, uint, void> CmdBindIndexBuffer;

    public static delegate* unmanaged<nint, uint, uint, uint, void> CmdDispatch;

    public static delegate* unmanaged<nint, ulong, ulong, uint, uint, VkBufferImageCopy*, void> CmdCopyBufferToImage;

    public static delegate* unmanaged<nint, ulong, uint, ulong, uint, VkBufferImageCopy*, void> CmdCopyImageToBuffer;

    public static delegate* unmanaged<nint, ulong, uint, ulong, uint, uint, VkImageBlit*, uint, void> CmdBlitImage;

    public static delegate* unmanaged[SuppressGCTransition]<nint, VkDependencyInfo*, void> CmdPipelineBarrier2Unchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, ulong, void> CmdBindPipelineUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, ulong, uint, uint, ulong*, uint, uint*, void> CmdBindDescriptorSetsUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, ulong, uint, uint, uint, void*, void> CmdPushConstantsUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, VkViewport*, void> CmdSetViewportUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, VkRect2D*, void> CmdSetScissorUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, uint, uint, void> CmdDrawUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, uint, int, uint, void> CmdDrawIndexedUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, ulong, ulong, uint, void> CmdBindIndexBufferUnchecked;

    public static delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, uint, void> CmdDispatchUnchecked;

    public static delegate* unmanaged<nint, uint*, uint*, int> GetPhysicalDeviceCalibrateableTimeDomains;

    public static delegate* unmanaged<nint, uint, VkCalibratedTimestampInfo*, ulong*, ulong*, int> GetCalibratedTimestamps;

    public static delegate* unmanaged<nint, VkQueryPoolCreateInfo*, void*, ulong*, int> CreateQueryPool;

    public static delegate* unmanaged<nint, ulong, void*, void> DestroyQueryPool;

    public static delegate* unmanaged<nint, ulong, uint, uint, nuint, void*, ulong, uint, int> GetQueryPoolResults;

    public static delegate* unmanaged<nint, ulong, uint, uint, void> CmdResetQueryPool;

    public static delegate* unmanaged<nint, ulong, ulong, uint, void> CmdWriteTimestamp2;

    public static bool LoadGlobal()
    {
        if (!VulkanLoader.Load())
        {
            return false;
        }

        CreateInstance = (delegate* unmanaged<VkInstanceCreateInfo*, void*, nint*, int>)VulkanLoader.GetFunction(0, "vkCreateInstance"u8);
        EnumerateInstanceLayerProperties = (delegate* unmanaged<uint*, VkLayerProperties*, int>)VulkanLoader.GetFunction(0, "vkEnumerateInstanceLayerProperties"u8);
        EnumerateInstanceExtensionProperties = (delegate* unmanaged<byte*, uint*, VkExtensionProperties*, int>)VulkanLoader.GetFunction(0, "vkEnumerateInstanceExtensionProperties"u8);
        return CreateInstance != null &&
            EnumerateInstanceLayerProperties != null &&
            EnumerateInstanceExtensionProperties != null;
    }

    public static bool LoadInstance(nint instance)
    {
        DestroyInstance = (delegate* unmanaged<nint, void*, void>)VulkanLoader.GetFunction(instance, "vkDestroyInstance"u8);
        EnumeratePhysicalDevices = (delegate* unmanaged<nint, uint*, nint*, int>)VulkanLoader.GetFunction(instance, "vkEnumeratePhysicalDevices"u8);
        GetPhysicalDeviceProperties = (delegate* unmanaged<nint, VkPhysicalDeviceProperties*, void>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceProperties"u8);
        GetPhysicalDeviceFeatures2 = (delegate* unmanaged<nint, VkPhysicalDeviceFeatures2*, void>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceFeatures2"u8);
        GetPhysicalDeviceProperties2 = (delegate* unmanaged<nint, VkPhysicalDeviceProperties2*, void>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceProperties2"u8);
        GetPhysicalDeviceQueueFamilyProperties = (delegate* unmanaged<nint, uint*, VkQueueFamilyProperties*, void>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceQueueFamilyProperties"u8);
        GetPhysicalDeviceMemoryProperties = (delegate* unmanaged<nint, VkPhysicalDeviceMemoryProperties*, void>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceMemoryProperties"u8);
        EnumerateDeviceExtensionProperties = (delegate* unmanaged<nint, byte*, uint*, VkExtensionProperties*, int>)VulkanLoader.GetFunction(instance, "vkEnumerateDeviceExtensionProperties"u8);
        CreateDevice = (delegate* unmanaged<nint, VkDeviceCreateInfo*, void*, nint*, int>)VulkanLoader.GetFunction(instance, "vkCreateDevice"u8);
        GetDeviceProcAddr = (delegate* unmanaged<nint, byte*, nint>)VulkanLoader.GetFunction(instance, "vkGetDeviceProcAddr"u8);
        return DestroyInstance != null &&
            EnumeratePhysicalDevices != null &&
            GetPhysicalDeviceProperties != null &&
            GetPhysicalDeviceFeatures2 != null &&
            GetPhysicalDeviceProperties2 != null &&
            GetPhysicalDeviceQueueFamilyProperties != null &&
            GetPhysicalDeviceMemoryProperties != null &&
            EnumerateDeviceExtensionProperties != null &&
            CreateDevice != null &&
            GetDeviceProcAddr != null;
    }

    public static bool LoadSurface(nint instance)
    {
        DestroySurface = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLoader.GetFunction(instance, "vkDestroySurfaceKHR"u8);
        GetPhysicalDeviceSurfaceSupport = (delegate* unmanaged<nint, uint, ulong, uint*, int>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceSurfaceSupportKHR"u8);
        GetPhysicalDeviceSurfaceCapabilities = (delegate* unmanaged<nint, ulong, VkSurfaceCapabilities*, int>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceSurfaceCapabilitiesKHR"u8);
        GetPhysicalDeviceSurfaceFormats = (delegate* unmanaged<nint, ulong, uint*, VkSurfaceFormat*, int>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceSurfaceFormatsKHR"u8);
        CreateWin32Surface = (delegate* unmanaged<nint, VkWin32SurfaceCreateInfo*, void*, ulong*, int>)VulkanLoader.GetFunction(instance, "vkCreateWin32SurfaceKHR"u8);
        return CreateWin32Surface != null &&
            DestroySurface != null &&
            GetPhysicalDeviceSurfaceSupport != null &&
            GetPhysicalDeviceSurfaceCapabilities != null &&
            GetPhysicalDeviceSurfaceFormats != null;
    }

    public static bool LoadTimeDomains(nint instance)
    {
        GetPhysicalDeviceCalibrateableTimeDomains = (delegate* unmanaged<nint, uint*, uint*, int>)VulkanLoader.GetFunction(instance, "vkGetPhysicalDeviceCalibrateableTimeDomainsEXT"u8);
        return GetPhysicalDeviceCalibrateableTimeDomains != null;
    }

    public static bool LoadTimes(nint device)
    {
        GetCalibratedTimestamps = (delegate* unmanaged<nint, uint, VkCalibratedTimestampInfo*, ulong*, ulong*, int>)GetDeviceFunction(device, "vkGetCalibratedTimestampsEXT"u8);
        CreateQueryPool = (delegate* unmanaged<nint, VkQueryPoolCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateQueryPool"u8);
        DestroyQueryPool = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyQueryPool"u8);
        GetQueryPoolResults = (delegate* unmanaged<nint, ulong, uint, uint, nuint, void*, ulong, uint, int>)GetDeviceFunction(device, "vkGetQueryPoolResults"u8);
        CmdResetQueryPool = (delegate* unmanaged<nint, ulong, uint, uint, void>)GetDeviceFunction(device, "vkCmdResetQueryPool"u8);
        CmdWriteTimestamp2 = (delegate* unmanaged<nint, ulong, ulong, uint, void>)GetDeviceFunction(device, "vkCmdWriteTimestamp2"u8);
        return GetCalibratedTimestamps != null &&
            CreateQueryPool != null &&
            DestroyQueryPool != null &&
            GetQueryPoolResults != null &&
            CmdResetQueryPool != null &&
            CmdWriteTimestamp2 != null;
    }

    public static bool LoadSwapchain(nint device)
    {
        CreateSwapchain = (delegate* unmanaged<nint, VkSwapchainCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateSwapchainKHR"u8);
        DestroySwapchain = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroySwapchainKHR"u8);
        GetSwapchainImages = (delegate* unmanaged<nint, ulong, uint*, ulong*, int>)GetDeviceFunction(device, "vkGetSwapchainImagesKHR"u8);
        AcquireNextImage = (delegate* unmanaged<nint, ulong, ulong, ulong, ulong, uint*, int>)GetDeviceFunction(device, "vkAcquireNextImageKHR"u8);
        QueuePresent = (delegate* unmanaged<nint, VkPresentInfo*, int>)GetDeviceFunction(device, "vkQueuePresentKHR"u8);
        return CreateSwapchain != null &&
            DestroySwapchain != null &&
            GetSwapchainImages != null &&
            AcquireNextImage != null &&
            QueuePresent != null;
    }

    public static bool LoadDevice(nint device)
    {
        DestroyDevice = (delegate* unmanaged<nint, void*, void>)GetDeviceFunction(device, "vkDestroyDevice"u8);
        GetDeviceQueue = (delegate* unmanaged<nint, uint, uint, nint*, void>)GetDeviceFunction(device, "vkGetDeviceQueue"u8);
        QueueWaitIdle = (delegate* unmanaged<nint, int>)GetDeviceFunction(device, "vkQueueWaitIdle"u8);
        CreateBuffer = (delegate* unmanaged<nint, VkBufferCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateBuffer"u8);
        DestroyBuffer = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyBuffer"u8);
        GetBufferMemoryRequirements = (delegate* unmanaged<nint, ulong, VkMemoryRequirements*, void>)GetDeviceFunction(device, "vkGetBufferMemoryRequirements"u8);
        AllocateMemory = (delegate* unmanaged<nint, VkMemoryAllocateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkAllocateMemory"u8);
        FreeMemory = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkFreeMemory"u8);
        BindBufferMemory = (delegate* unmanaged<nint, ulong, ulong, ulong, int>)GetDeviceFunction(device, "vkBindBufferMemory"u8);
        MapMemory = (delegate* unmanaged<nint, ulong, ulong, ulong, uint, void**, int>)GetDeviceFunction(device, "vkMapMemory"u8);
        GetBufferDeviceAddress = (delegate* unmanaged<nint, VkBufferDeviceAddressInfo*, ulong>)GetDeviceFunction(device, "vkGetBufferDeviceAddress"u8);
        CreateImage = (delegate* unmanaged<nint, VkImageCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateImage"u8);
        DestroyImage = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyImage"u8);
        GetImageMemoryRequirements = (delegate* unmanaged<nint, ulong, VkMemoryRequirements*, void>)GetDeviceFunction(device, "vkGetImageMemoryRequirements"u8);
        BindImageMemory = (delegate* unmanaged<nint, ulong, ulong, ulong, int>)GetDeviceFunction(device, "vkBindImageMemory"u8);
        CreateImageView = (delegate* unmanaged<nint, VkImageViewCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateImageView"u8);
        DestroyImageView = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyImageView"u8);
        CreateSampler = (delegate* unmanaged<nint, VkSamplerCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateSampler"u8);
        DestroySampler = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroySampler"u8);
        GetDescriptorSetLayoutSupport = (delegate* unmanaged<nint, VkDescriptorSetLayoutCreateInfo*, VkDescriptorSetLayoutSupport*, void>)GetDeviceFunction(device, "vkGetDescriptorSetLayoutSupport"u8);
        CreateDescriptorSetLayout = (delegate* unmanaged<nint, VkDescriptorSetLayoutCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateDescriptorSetLayout"u8);
        DestroyDescriptorSetLayout = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyDescriptorSetLayout"u8);
        CreateDescriptorPool = (delegate* unmanaged<nint, VkDescriptorPoolCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateDescriptorPool"u8);
        DestroyDescriptorPool = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyDescriptorPool"u8);
        AllocateDescriptorSets = (delegate* unmanaged<nint, VkDescriptorSetAllocateInfo*, ulong*, int>)GetDeviceFunction(device, "vkAllocateDescriptorSets"u8);
        UpdateDescriptorSets = (delegate* unmanaged<nint, uint, VkWriteDescriptorSet*, uint, void*, void>)GetDeviceFunction(device, "vkUpdateDescriptorSets"u8);
        CreatePipelineLayout = (delegate* unmanaged<nint, VkPipelineLayoutCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreatePipelineLayout"u8);
        DestroyPipelineLayout = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyPipelineLayout"u8);
        CreateShaderModule = (delegate* unmanaged<nint, VkShaderModuleCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateShaderModule"u8);
        DestroyShaderModule = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyShaderModule"u8);
        CreateGraphicsPipelines = (delegate* unmanaged<nint, ulong, uint, VkGraphicsPipelineCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateGraphicsPipelines"u8);
        CreateComputePipelines = (delegate* unmanaged<nint, ulong, uint, VkComputePipelineCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateComputePipelines"u8);
        DestroyPipeline = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyPipeline"u8);
        CreateSemaphore = (delegate* unmanaged<nint, VkSemaphoreCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateSemaphore"u8);
        DestroySemaphore = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroySemaphore"u8);
        GetSemaphoreCounterValue = (delegate* unmanaged<nint, ulong, ulong*, int>)GetDeviceFunction(device, "vkGetSemaphoreCounterValue"u8);
        WaitSemaphores = (delegate* unmanaged<nint, VkSemaphoreWaitInfo*, ulong, int>)GetDeviceFunction(device, "vkWaitSemaphores"u8);
        CreateCommandPool = (delegate* unmanaged<nint, VkCommandPoolCreateInfo*, void*, ulong*, int>)GetDeviceFunction(device, "vkCreateCommandPool"u8);
        DestroyCommandPool = (delegate* unmanaged<nint, ulong, void*, void>)GetDeviceFunction(device, "vkDestroyCommandPool"u8);
        ResetCommandPool = (delegate* unmanaged<nint, ulong, uint, int>)GetDeviceFunction(device, "vkResetCommandPool"u8);
        AllocateCommandBuffers = (delegate* unmanaged<nint, VkCommandBufferAllocateInfo*, nint*, int>)GetDeviceFunction(device, "vkAllocateCommandBuffers"u8);
        BeginCommandBuffer = (delegate* unmanaged<nint, VkCommandBufferBeginInfo*, int>)GetDeviceFunction(device, "vkBeginCommandBuffer"u8);
        EndCommandBuffer = (delegate* unmanaged<nint, int>)GetDeviceFunction(device, "vkEndCommandBuffer"u8);
        QueueSubmit2 = (delegate* unmanaged<nint, uint, VkSubmitInfo2*, ulong, int>)GetDeviceFunction(device, "vkQueueSubmit2"u8);
        CmdPipelineBarrier2 = (delegate* unmanaged<nint, VkDependencyInfo*, void>)GetDeviceFunction(device, "vkCmdPipelineBarrier2"u8);
        CmdBeginRendering = (delegate* unmanaged<nint, VkRenderingInfo*, void>)GetDeviceFunction(device, "vkCmdBeginRendering"u8);
        CmdEndRendering = (delegate* unmanaged<nint, void>)GetDeviceFunction(device, "vkCmdEndRendering"u8);
        CmdBindPipeline = (delegate* unmanaged<nint, uint, ulong, void>)GetDeviceFunction(device, "vkCmdBindPipeline"u8);
        CmdBindDescriptorSets = (delegate* unmanaged<nint, uint, ulong, uint, uint, ulong*, uint, uint*, void>)GetDeviceFunction(device, "vkCmdBindDescriptorSets"u8);
        CmdPushConstants = (delegate* unmanaged<nint, ulong, uint, uint, uint, void*, void>)GetDeviceFunction(device, "vkCmdPushConstants"u8);
        CmdSetViewport = (delegate* unmanaged<nint, uint, uint, VkViewport*, void>)GetDeviceFunction(device, "vkCmdSetViewport"u8);
        CmdSetScissor = (delegate* unmanaged<nint, uint, uint, VkRect2D*, void>)GetDeviceFunction(device, "vkCmdSetScissor"u8);
        CmdDraw = (delegate* unmanaged<nint, uint, uint, uint, uint, void>)GetDeviceFunction(device, "vkCmdDraw"u8);
        CmdDrawIndexed = (delegate* unmanaged<nint, uint, uint, uint, int, uint, void>)GetDeviceFunction(device, "vkCmdDrawIndexed"u8);
        CmdBindIndexBuffer = (delegate* unmanaged<nint, ulong, ulong, uint, void>)GetDeviceFunction(device, "vkCmdBindIndexBuffer"u8);
        CmdDispatch = (delegate* unmanaged<nint, uint, uint, uint, void>)GetDeviceFunction(device, "vkCmdDispatch"u8);
        CmdCopyBufferToImage = (delegate* unmanaged<nint, ulong, ulong, uint, uint, VkBufferImageCopy*, void>)GetDeviceFunction(device, "vkCmdCopyBufferToImage"u8);
        CmdCopyImageToBuffer = (delegate* unmanaged<nint, ulong, uint, ulong, uint, VkBufferImageCopy*, void>)GetDeviceFunction(device, "vkCmdCopyImageToBuffer"u8);
        CmdBlitImage = (delegate* unmanaged<nint, ulong, uint, ulong, uint, uint, VkImageBlit*, uint, void>)GetDeviceFunction(device, "vkCmdBlitImage"u8);
        CmdPipelineBarrier2Unchecked = (delegate* unmanaged[SuppressGCTransition]<nint, VkDependencyInfo*, void>)GetDeviceFunction(device, "vkCmdPipelineBarrier2"u8);
        CmdBindPipelineUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, ulong, void>)GetDeviceFunction(device, "vkCmdBindPipeline"u8);
        CmdBindDescriptorSetsUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, ulong, uint, uint, ulong*, uint, uint*, void>)GetDeviceFunction(device, "vkCmdBindDescriptorSets"u8);
        CmdPushConstantsUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, ulong, uint, uint, uint, void*, void>)GetDeviceFunction(device, "vkCmdPushConstants"u8);
        CmdSetViewportUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, VkViewport*, void>)GetDeviceFunction(device, "vkCmdSetViewport"u8);
        CmdSetScissorUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, VkRect2D*, void>)GetDeviceFunction(device, "vkCmdSetScissor"u8);
        CmdDrawUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, uint, uint, void>)GetDeviceFunction(device, "vkCmdDraw"u8);
        CmdDrawIndexedUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, uint, int, uint, void>)GetDeviceFunction(device, "vkCmdDrawIndexed"u8);
        CmdBindIndexBufferUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, ulong, ulong, uint, void>)GetDeviceFunction(device, "vkCmdBindIndexBuffer"u8);
        CmdDispatchUnchecked = (delegate* unmanaged[SuppressGCTransition]<nint, uint, uint, uint, void>)GetDeviceFunction(device, "vkCmdDispatch"u8);
        return DestroyDevice != null &&
            GetDeviceQueue != null &&
            QueueWaitIdle != null &&
            CreateBuffer != null &&
            DestroyBuffer != null &&
            GetBufferMemoryRequirements != null &&
            AllocateMemory != null &&
            FreeMemory != null &&
            BindBufferMemory != null &&
            MapMemory != null &&
            GetBufferDeviceAddress != null &&
            CreateImage != null &&
            DestroyImage != null &&
            GetImageMemoryRequirements != null &&
            BindImageMemory != null &&
            CreateImageView != null &&
            DestroyImageView != null &&
            CreateSampler != null &&
            DestroySampler != null &&
            GetDescriptorSetLayoutSupport != null &&
            CreateDescriptorSetLayout != null &&
            DestroyDescriptorSetLayout != null &&
            CreateDescriptorPool != null &&
            DestroyDescriptorPool != null &&
            AllocateDescriptorSets != null &&
            UpdateDescriptorSets != null &&
            CreatePipelineLayout != null &&
            DestroyPipelineLayout != null &&
            CreateShaderModule != null &&
            DestroyShaderModule != null &&
            CreateGraphicsPipelines != null &&
            CreateComputePipelines != null &&
            DestroyPipeline != null &&
            CreateSemaphore != null &&
            DestroySemaphore != null &&
            GetSemaphoreCounterValue != null &&
            WaitSemaphores != null &&
            CreateCommandPool != null &&
            DestroyCommandPool != null &&
            ResetCommandPool != null &&
            AllocateCommandBuffers != null &&
            BeginCommandBuffer != null &&
            EndCommandBuffer != null &&
            QueueSubmit2 != null &&
            CmdPipelineBarrier2 != null &&
            CmdBeginRendering != null &&
            CmdEndRendering != null &&
            CmdBindPipeline != null &&
            CmdBindDescriptorSets != null &&
            CmdPushConstants != null &&
            CmdSetViewport != null &&
            CmdSetScissor != null &&
            CmdDraw != null &&
            CmdDrawIndexed != null &&
            CmdBindIndexBuffer != null &&
            CmdDispatch != null &&
            CmdCopyBufferToImage != null &&
            CmdCopyImageToBuffer != null &&
            CmdBlitImage != null &&
            CmdPipelineBarrier2Unchecked != null &&
            CmdBindPipelineUnchecked != null &&
            CmdBindDescriptorSetsUnchecked != null &&
            CmdPushConstantsUnchecked != null &&
            CmdSetViewportUnchecked != null &&
            CmdSetScissorUnchecked != null &&
            CmdDrawUnchecked != null &&
            CmdDrawIndexedUnchecked != null &&
            CmdBindIndexBufferUnchecked != null &&
            CmdDispatchUnchecked != null;
    }

    private static nint GetDeviceFunction(nint device, ReadOnlySpan<byte> name)
    {
        Span<byte> terminated = stackalloc byte[VulkanLoader.MaximumNameLength + 1];
        name.CopyTo(terminated);
        terminated[name.Length] = 0;
        fixed (byte* namePointer = terminated)
        {
            unsafe
            {
                return GetDeviceProcAddr(device, namePointer);
            }
        }
    }
}
