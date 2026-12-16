// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkSwapchainCreateInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint Flags;
    public ulong Surface;
    public uint MinImageCount;
    public uint ImageFormat;
    public uint ImageColorSpace;
    public VkExtent2D ImageExtent;
    public uint ImageArrayLayers;
    public uint ImageUsage;
    public uint ImageSharingMode;
    public uint QueueFamilyIndexCount;
    public uint* QueueFamilyIndices;
    public uint PreTransform;
    public uint CompositeAlpha;
    public uint PresentMode;
    public uint Clipped;
    public ulong OldSwapchain;
}
