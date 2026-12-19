// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Sequential)]
internal struct VkSamplerCreateInfo
{
    public VkStructureType Type;
    public void* Next;
    public uint Flags;
    public uint MagFilter;
    public uint MinFilter;
    public uint MipmapMode;
    public uint AddressModeU;
    public uint AddressModeV;
    public uint AddressModeW;
    public float MipLodBias;
    public uint AnisotropyEnable;
    public float MaxAnisotropy;
    public uint CompareEnable;
    public uint CompareOp;
    public float MinLod;
    public float MaxLod;
    public uint BorderColor;
    public uint UnnormalizedCoordinates;
}
