// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GpuRenderPipelineOptions
{
    public GpuShader Shader { get; init; }

    public StringSpan VertexEntryPoint { get; init; }

    public StringSpan FragmentEntryPoint { get; init; }

    public GpuPixelFormat ColorFormat { get; init; }

    public bool IsMultisampled { get; init; }

    public GpuCompare DepthCompare { get; init; }

    public bool IsDepthWritten { get; init; }

    public GpuBlend Blend { get; init; }

    public GpuCull Cull { get; init; }
}
