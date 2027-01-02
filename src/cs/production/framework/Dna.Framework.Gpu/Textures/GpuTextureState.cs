// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal partial struct GpuTextureState
{
    public int Width;
    public int Height;
    public int MipmapCount;
    public GpuPixelFormat Format;
    public bool IsMultisampled;
    public ulong GpuId;
    public bool IsSwapchain;
}
