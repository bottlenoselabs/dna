// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly ref struct GpuComputePipelineOptions
{
    public ReadOnlySpan<byte> ShaderSource { get; init; }

    public ReadOnlySpan<byte> EntryPoint { get; init; }

    public int GroupWidth { get; init; }

    public int GroupHeight { get; init; }
}
