// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuFormatFunctions
{
    public static bool TakesLinearColors(GpuFormat format)
    {
        return format is GpuFormat.Bgra8Srgb or GpuFormat.Rgba8Srgb or GpuFormat.Rgba16Float;
    }
}
