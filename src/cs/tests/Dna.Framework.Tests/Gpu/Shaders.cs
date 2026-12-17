// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class Shaders
{
    public static GpuShader Instances => Read(nameof(Instances));

    public static GpuShader Numbers => Read(nameof(Numbers));

    public static GpuShader DepthPicture => Read(nameof(DepthPicture));

    public static GpuShader Picture => Read(nameof(Picture));

    public static GpuShader Shadow => Read(nameof(Shadow));

    public static GpuShader Triangle => Read(nameof(Triangle));

    public static string CookedFolder => System.IO.File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt")).Trim();

    private static GpuShader Read(string name)
    {
        var shader = GpuShader.ReadFromFile(Encoding.UTF8.GetBytes($"Shaders/{name}.shader"));
        Assert.True(!shader.Bytes.IsEmpty || GpuDevice.Api == GpuApi.None, $"The shader {name} is empty.");
        return shader;
    }
}
