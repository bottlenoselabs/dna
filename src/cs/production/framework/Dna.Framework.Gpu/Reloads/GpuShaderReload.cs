// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
[StructLayout(LayoutKind.Auto)]
internal struct GpuShaderReload
{
    public MemoryBlock Next;
    public Handle<GpuRenderPipelineState> RenderPipeline;
    public Handle<GpuComputePipelineState> ComputePipeline;
    public MemoryBlock Texts;
    public int PathLength;
    public int FirstEntryPointLength;
    public ulong Hash;
    public GpuPixelFormat ColorFormat;
    public bool IsMultisampled;
    public GpuCompare DepthCompare;
    public bool IsDepthWritten;
    public GpuBlend Blend;
    public GpuCull Cull;
    public bool IsCompute;
    public int GroupWidth;
    public int GroupHeight;

    public readonly StringSpan Path => Texts.Bytes[..PathLength];

    public readonly StringSpan FirstEntryPoint => Texts.Bytes.Slice(PathLength, FirstEntryPointLength);

    public readonly StringSpan SecondEntryPoint => Texts.Bytes[(PathLength + FirstEntryPointLength)..];
}
