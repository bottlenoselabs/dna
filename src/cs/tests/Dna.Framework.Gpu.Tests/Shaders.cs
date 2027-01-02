// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class Shaders
{
    public static GpuShader Instances => Read(nameof(Instances));

    public static GpuShader Numbers => Read(nameof(Numbers));

    public static GpuShader DepthImage => Read(nameof(DepthImage));

    public static GpuShader Image => Read(nameof(Image));

    public static GpuShader Shadow => Read(nameof(Shadow));

    public static GpuShader Triangle => Read(nameof(Triangle));

    public static string GetCookedPath(string name)
    {
        var folder = GpuApiFunctions.GetName(Gpu.Api).AsUtf8().ToArray();
        for (var i = 0; i < folder.Length; i++)
        {
            folder[i] = Utf8.ToLowerAscii(folder[i]);
        }

        return Path.Combine(CookedAssets.Folder, $"shaders/{Encoding.UTF8.GetString(folder)}/{name}.shader");
    }

    private static GpuShader Read(string name)
    {
        var shader = GpuShader.ReadFromFile(Encoding.UTF8.GetBytes($"Shaders/{name}.shader"));
        Assert.True(!shader.Bytes.IsEmpty || Gpu.Api == GpuApi.None, $"The shader {name} is empty.");
        return shader;
    }
}
