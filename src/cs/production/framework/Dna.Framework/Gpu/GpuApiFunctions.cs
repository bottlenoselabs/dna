// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuApiFunctions
{
    public static StringSpan GetName(GpuApi api)
    {
        return api switch
        {
            GpuApi.Metal => "Metal"u8,
            GpuApi.Vulkan => "Vulkan"u8,
            GpuApi.WebGpu => "WebGpu"u8,
            _ => "None"u8
        };
    }

    public static bool TryParse(ReadOnlySpan<byte> name, out GpuApi api)
    {
        for (api = GpuApi.None; api <= GpuApi.WebGpu; api++)
        {
            if (name.SequenceEqual(GetName(api).AsUtf8()))
            {
                return true;
            }
        }

        api = GpuApi.Default;
        return false;
    }
}
