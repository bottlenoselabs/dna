// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct GpuSamplerOptions
{
    public GpuFilter Filter { get; init; }

    public GpuMipmapFilter MipmapFilter { get; init; }

    public GpuWrap Wrap { get; init; }

    public GpuCompare DepthCompare { get; init; }
}
