// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal partial struct GpuRenderPipelineState
{
    public GpuCompare DepthCompare;
    public bool UsesDepth;
    public GpuPixelFormat ColorFormat;
    public bool IsMultisampled;
    public GpuCull Cull;

    public readonly bool HasColor => ColorFormat != GpuPixelFormat.None;
}
