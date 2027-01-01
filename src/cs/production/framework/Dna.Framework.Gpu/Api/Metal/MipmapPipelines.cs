// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[ArrayFixed<GpuRenderPipeline>(Length)]
internal partial struct MipmapPipelines
{
    public const int Length = (int)GpuPixelFormat.Rgba8Srgb + 1;
}
