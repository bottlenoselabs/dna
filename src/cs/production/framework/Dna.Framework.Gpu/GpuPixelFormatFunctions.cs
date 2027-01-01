// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuPixelFormatFunctions
{
    public static bool TakesLinearColors(GpuPixelFormat format)
    {
        return format is GpuPixelFormat.Bgra8Srgb or GpuPixelFormat.Rgba8Srgb or GpuPixelFormat.Rgba16Float;
    }
}
