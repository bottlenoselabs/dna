// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class GpuShaderTests : IDisposable
{
    public GpuShaderTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Fact]
    public void WhenAShaderIsRead_ThenItHasTheBytesOfItsCookedFile()
    {
        var expected = System.IO.File.ReadAllBytes(Path.Combine(Shaders.CookedFolder, "shaders", "triangle.shader"));

        var shader = GpuShader.ReadFromFile("Shaders/Triangle.shader"u8);
        var bytes = shader.Bytes.ToArray();
        shader.Destroy();

        Assert.Equal(expected, bytes);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public unsafe void WhenAShaderIsRead_ThenItsCodeIsAlignedAsVulkanNeeds()
    {
        var shader = Shaders.Triangle;
        nuint address;
        fixed (byte* code = shader.Bytes)
        {
            address = (nuint)code;
        }

        shader.Destroy();

        Assert.Equal(0u, address % sizeof(uint));
    }

    [Fact]
    public void WhenAMissingShaderIsRead_ThenItIsLoggedAndHasNoBytes()
    {
        var shader = GpuShader.ReadFromFile("Shaders/Missing.shader"u8);
        var length = shader.Bytes.Length;
        shader.Destroy();

        Assert.Equal(0, length);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("Shaders/Missing.shader", message, StringComparison.Ordinal);
        Assert.Contains("isn't cooked", message, StringComparison.Ordinal);
        Assert.Contains("Assetyard -- cook", message, StringComparison.Ordinal);
    }
}
