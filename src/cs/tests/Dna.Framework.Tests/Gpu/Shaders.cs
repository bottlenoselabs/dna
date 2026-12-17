// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class Shaders
{
    public static byte[] Numbers => Read(nameof(Numbers));

    public static byte[] Picture => Read(nameof(Picture));

    public static byte[] Triangle => Read(nameof(Triangle));

    private static byte[] Read(string name)
    {
        var shader = GpuShader.ReadFromFile(Encoding.UTF8.GetBytes($"Shaders/{name}.shader"));
        var bytes = shader.Bytes.ToArray();
        shader.Destroy();
        Assert.True(bytes.Length > 0 || GpuDevice.Api == GpuApi.None, $"The shader {name} is empty.");
        return bytes;
    }
}
