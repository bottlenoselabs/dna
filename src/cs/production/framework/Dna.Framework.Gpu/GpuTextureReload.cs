// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal struct GpuTextureReload
{
    public MemoryBlock Next;
    public GpuTexture Texture;
    public MemoryBlock Path;
    public ulong Hash;
}
