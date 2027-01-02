// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class UiTestPixels
{
    public static uint[] Read(GpuTexture color, int size)
    {
        var pixels = new uint[size * size];
        unsafe
        {
            color.ReadPixels(MemoryMarshal.AsBytes(pixels.AsSpan()));
        }

        return pixels;
    }
}
