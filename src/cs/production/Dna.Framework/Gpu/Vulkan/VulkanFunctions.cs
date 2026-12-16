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

    public static delegate* unmanaged<nint, uint*, VkQueueFamilyProperties*, void> GetPhysicalDeviceQueueFamilyProperties;

    public static delegate* unmanaged<nint, VkPhysicalDeviceMemoryProperties*, void> GetPhysicalDeviceMemoryProperties;

    public static delegate* unmanaged<nint, byte*, uint*, VkExtensionProperties*, int> EnumerateDeviceExtensionProperties;

    public static delegate* unmanaged<nint, VkDeviceCreateInfo*, void*, nint*, int> CreateDevice;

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

    public static bool LoadGlobal()
    {
        CreateInstance = (delegate* unmanaged<VkInstanceCreateInfo*, void*, nint*, int>)VulkanLibrary.GetFunction(0, "vkCreateInstance"u8);
        EnumerateInstanceLayerProperties = (delegate* unmanaged<uint*, VkLayerProperties*, int>)VulkanLibrary.GetFunction(0, "vkEnumerateInstanceLayerProperties"u8);
        EnumerateInstanceExtensionProperties = (delegate* unmanaged<byte*, uint*, VkExtensionProperties*, int>)VulkanLibrary.GetFunction(0, "vkEnumerateInstanceExtensionProperties"u8);
        return CreateInstance != null &&
            EnumerateInstanceLayerProperties != null &&
            EnumerateInstanceExtensionProperties != null;
    }

    public static bool LoadInstance(nint instance)
    {
        DestroyInstance = (delegate* unmanaged<nint, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyInstance"u8);
        EnumeratePhysicalDevices = (delegate* unmanaged<nint, uint*, nint*, int>)VulkanLibrary.GetFunction(instance, "vkEnumeratePhysicalDevices"u8);
        GetPhysicalDeviceProperties = (delegate* unmanaged<nint, VkPhysicalDeviceProperties*, void>)VulkanLibrary.GetFunction(instance, "vkGetPhysicalDeviceProperties"u8);
        GetPhysicalDeviceFeatures2 = (delegate* unmanaged<nint, VkPhysicalDeviceFeatures2*, void>)VulkanLibrary.GetFunction(instance, "vkGetPhysicalDeviceFeatures2"u8);
        GetPhysicalDeviceQueueFamilyProperties = (delegate* unmanaged<nint, uint*, VkQueueFamilyProperties*, void>)VulkanLibrary.GetFunction(instance, "vkGetPhysicalDeviceQueueFamilyProperties"u8);
        GetPhysicalDeviceMemoryProperties = (delegate* unmanaged<nint, VkPhysicalDeviceMemoryProperties*, void>)VulkanLibrary.GetFunction(instance, "vkGetPhysicalDeviceMemoryProperties"u8);
        EnumerateDeviceExtensionProperties = (delegate* unmanaged<nint, byte*, uint*, VkExtensionProperties*, int>)VulkanLibrary.GetFunction(instance, "vkEnumerateDeviceExtensionProperties"u8);
        CreateDevice = (delegate* unmanaged<nint, VkDeviceCreateInfo*, void*, nint*, int>)VulkanLibrary.GetFunction(instance, "vkCreateDevice"u8);
        DestroyDevice = (delegate* unmanaged<nint, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyDevice"u8);
        GetDeviceQueue = (delegate* unmanaged<nint, uint, uint, nint*, void>)VulkanLibrary.GetFunction(instance, "vkGetDeviceQueue"u8);
        QueueWaitIdle = (delegate* unmanaged<nint, int>)VulkanLibrary.GetFunction(instance, "vkQueueWaitIdle"u8);
        CreateBuffer = (delegate* unmanaged<nint, VkBufferCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateBuffer"u8);
        DestroyBuffer = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyBuffer"u8);
        GetBufferMemoryRequirements = (delegate* unmanaged<nint, ulong, VkMemoryRequirements*, void>)VulkanLibrary.GetFunction(instance, "vkGetBufferMemoryRequirements"u8);
        AllocateMemory = (delegate* unmanaged<nint, VkMemoryAllocateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkAllocateMemory"u8);
        FreeMemory = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkFreeMemory"u8);
        BindBufferMemory = (delegate* unmanaged<nint, ulong, ulong, ulong, int>)VulkanLibrary.GetFunction(instance, "vkBindBufferMemory"u8);
        MapMemory = (delegate* unmanaged<nint, ulong, ulong, ulong, uint, void**, int>)VulkanLibrary.GetFunction(instance, "vkMapMemory"u8);
        GetBufferDeviceAddress = (delegate* unmanaged<nint, VkBufferDeviceAddressInfo*, ulong>)VulkanLibrary.GetFunction(instance, "vkGetBufferDeviceAddress"u8);
        CreateImage = (delegate* unmanaged<nint, VkImageCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateImage"u8);
        DestroyImage = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyImage"u8);
        GetImageMemoryRequirements = (delegate* unmanaged<nint, ulong, VkMemoryRequirements*, void>)VulkanLibrary.GetFunction(instance, "vkGetImageMemoryRequirements"u8);
        BindImageMemory = (delegate* unmanaged<nint, ulong, ulong, ulong, int>)VulkanLibrary.GetFunction(instance, "vkBindImageMemory"u8);
        CreateImageView = (delegate* unmanaged<nint, VkImageViewCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateImageView"u8);
        DestroyImageView = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyImageView"u8);
        CreateSampler = (delegate* unmanaged<nint, VkSamplerCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateSampler"u8);
        DestroySampler = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroySampler"u8);
        GetDescriptorSetLayoutSupport = (delegate* unmanaged<nint, VkDescriptorSetLayoutCreateInfo*, VkDescriptorSetLayoutSupport*, void>)VulkanLibrary.GetFunction(instance, "vkGetDescriptorSetLayoutSupport"u8);
        CreateDescriptorSetLayout = (delegate* unmanaged<nint, VkDescriptorSetLayoutCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateDescriptorSetLayout"u8);
        DestroyDescriptorSetLayout = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyDescriptorSetLayout"u8);
        CreateDescriptorPool = (delegate* unmanaged<nint, VkDescriptorPoolCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateDescriptorPool"u8);
        DestroyDescriptorPool = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyDescriptorPool"u8);
        AllocateDescriptorSets = (delegate* unmanaged<nint, VkDescriptorSetAllocateInfo*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkAllocateDescriptorSets"u8);
        UpdateDescriptorSets = (delegate* unmanaged<nint, uint, VkWriteDescriptorSet*, uint, void*, void>)VulkanLibrary.GetFunction(instance, "vkUpdateDescriptorSets"u8);
        CreatePipelineLayout = (delegate* unmanaged<nint, VkPipelineLayoutCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreatePipelineLayout"u8);
        DestroyPipelineLayout = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyPipelineLayout"u8);
        CreateShaderModule = (delegate* unmanaged<nint, VkShaderModuleCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateShaderModule"u8);
        DestroyShaderModule = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyShaderModule"u8);
        CreateGraphicsPipelines = (delegate* unmanaged<nint, ulong, uint, VkGraphicsPipelineCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateGraphicsPipelines"u8);
        CreateComputePipelines = (delegate* unmanaged<nint, ulong, uint, VkComputePipelineCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateComputePipelines"u8);
        DestroyPipeline = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyPipeline"u8);
        CreateSemaphore = (delegate* unmanaged<nint, VkSemaphoreCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateSemaphore"u8);
        DestroySemaphore = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroySemaphore"u8);
        GetSemaphoreCounterValue = (delegate* unmanaged<nint, ulong, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkGetSemaphoreCounterValue"u8);
        WaitSemaphores = (delegate* unmanaged<nint, VkSemaphoreWaitInfo*, ulong, int>)VulkanLibrary.GetFunction(instance, "vkWaitSemaphores"u8);
        CreateCommandPool = (delegate* unmanaged<nint, VkCommandPoolCreateInfo*, void*, ulong*, int>)VulkanLibrary.GetFunction(instance, "vkCreateCommandPool"u8);
        DestroyCommandPool = (delegate* unmanaged<nint, ulong, void*, void>)VulkanLibrary.GetFunction(instance, "vkDestroyCommandPool"u8);
        ResetCommandPool = (delegate* unmanaged<nint, ulong, uint, int>)VulkanLibrary.GetFunction(instance, "vkResetCommandPool"u8);
        AllocateCommandBuffers = (delegate* unmanaged<nint, VkCommandBufferAllocateInfo*, nint*, int>)VulkanLibrary.GetFunction(instance, "vkAllocateCommandBuffers"u8);
        BeginCommandBuffer = (delegate* unmanaged<nint, VkCommandBufferBeginInfo*, int>)VulkanLibrary.GetFunction(instance, "vkBeginCommandBuffer"u8);
        EndCommandBuffer = (delegate* unmanaged<nint, int>)VulkanLibrary.GetFunction(instance, "vkEndCommandBuffer"u8);
        QueueSubmit2 = (delegate* unmanaged<nint, uint, VkSubmitInfo2*, ulong, int>)VulkanLibrary.GetFunction(instance, "vkQueueSubmit2"u8);
        CmdPipelineBarrier2 = (delegate* unmanaged<nint, VkDependencyInfo*, void>)VulkanLibrary.GetFunction(instance, "vkCmdPipelineBarrier2"u8);
        CmdBeginRendering = (delegate* unmanaged<nint, VkRenderingInfo*, void>)VulkanLibrary.GetFunction(instance, "vkCmdBeginRendering"u8);
        CmdEndRendering = (delegate* unmanaged<nint, void>)VulkanLibrary.GetFunction(instance, "vkCmdEndRendering"u8);
        CmdBindPipeline = (delegate* unmanaged<nint, uint, ulong, void>)VulkanLibrary.GetFunction(instance, "vkCmdBindPipeline"u8);
        CmdBindDescriptorSets = (delegate* unmanaged<nint, uint, ulong, uint, uint, ulong*, uint, uint*, void>)VulkanLibrary.GetFunction(instance, "vkCmdBindDescriptorSets"u8);
        CmdPushConstants = (delegate* unmanaged<nint, ulong, uint, uint, uint, void*, void>)VulkanLibrary.GetFunction(instance, "vkCmdPushConstants"u8);
        CmdSetViewport = (delegate* unmanaged<nint, uint, uint, VkViewport*, void>)VulkanLibrary.GetFunction(instance, "vkCmdSetViewport"u8);
        CmdSetScissor = (delegate* unmanaged<nint, uint, uint, VkRect2D*, void>)VulkanLibrary.GetFunction(instance, "vkCmdSetScissor"u8);
        CmdDraw = (delegate* unmanaged<nint, uint, uint, uint, uint, void>)VulkanLibrary.GetFunction(instance, "vkCmdDraw"u8);
        CmdDrawIndexed = (delegate* unmanaged<nint, uint, uint, uint, int, uint, void>)VulkanLibrary.GetFunction(instance, "vkCmdDrawIndexed"u8);
        CmdBindIndexBuffer = (delegate* unmanaged<nint, ulong, ulong, uint, void>)VulkanLibrary.GetFunction(instance, "vkCmdBindIndexBuffer"u8);
        CmdDispatch = (delegate* unmanaged<nint, uint, uint, uint, void>)VulkanLibrary.GetFunction(instance, "vkCmdDispatch"u8);
        CmdCopyBufferToImage = (delegate* unmanaged<nint, ulong, ulong, uint, uint, VkBufferImageCopy*, void>)VulkanLibrary.GetFunction(instance, "vkCmdCopyBufferToImage"u8);
        CmdCopyImageToBuffer = (delegate* unmanaged<nint, ulong, uint, ulong, uint, VkBufferImageCopy*, void>)VulkanLibrary.GetFunction(instance, "vkCmdCopyImageToBuffer"u8);
        CmdBlitImage = (delegate* unmanaged<nint, ulong, uint, ulong, uint, uint, VkImageBlit*, uint, void>)VulkanLibrary.GetFunction(instance, "vkCmdBlitImage"u8);
        return DestroyInstance != null &&
            EnumeratePhysicalDevices != null &&
            GetPhysicalDeviceProperties != null &&
            GetPhysicalDeviceFeatures2 != null &&
            GetPhysicalDeviceQueueFamilyProperties != null &&
            GetPhysicalDeviceMemoryProperties != null &&
            EnumerateDeviceExtensionProperties != null &&
            CreateDevice != null &&
            DestroyDevice != null &&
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
            CmdBlitImage != null;
    }
}
