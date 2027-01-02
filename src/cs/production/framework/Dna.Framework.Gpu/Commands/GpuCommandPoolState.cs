// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Auto)]
internal partial struct GpuCommandPoolState
{
    public long RecordingId;
    public bool IsTimed;
    public bool IsInRenderPass;
    public GpuPixelFormat ColorFormat;
    public bool IsMultisampled;
    public bool HasResolveTarget;
    public bool HasDepth;
    public bool IsDepthKept;
    public bool IsSkippingDraws;
    public float ClearDepth;
    public GpuHeap FrameMemory;
    public long FrameMemoryBytes;
    public long FrameMemoryUsedBytes;

    public readonly bool HasColor => ColorFormat != GpuPixelFormat.None;
}
