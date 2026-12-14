// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[InlineArray(Length)]
internal struct MipmapPipelines
{
    public const int Length = (int)GpuFormat.Rgba8Srgb + 1;

    private GpuRenderPipeline _first;
}
