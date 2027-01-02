// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class GpuShaderTests : IDisposable
{
    private const int HeaderWordCount = 5;
    private const uint CapabilityInstruction = (2 << 16) | 17;
    private const uint SampledImageArrayNonUniformIndexing = 5307;

    private readonly bool _areTestsWithoutGpu = Gpu.AreTestsWithoutGpu;

    public GpuShaderTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Gpu.AreTestsWithoutGpu = _areTestsWithoutGpu;
        LogMessages.Release();
    }

    [Fact]
    public void WhenAShaderIsRead_ThenItHasTheBytesOfItsCookedFile()
    {
        TestGpu.SkipUnlessItDraws();
        var expected = DotNetFile.ReadAllBytes(Shaders.GetCookedPath("triangle"));

        var shader = GpuShader.ReadFromFile("Shaders/Triangle.shader"u8);
        var bytes = shader.Bytes.ToArray();
        shader.Destroy();

        Assert.Equal(expected, bytes);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAShaderIsRead_ThenItsCodeIsAlignedAsVulkanNeeds()
    {
        TestGpu.SkipUnlessItDraws();
        var shader = Shaders.Triangle;
        nuint address;
        unsafe
        {
            fixed (byte* code = shader.Bytes)
            {
                address = (nuint)code;
            }
        }

        shader.Destroy();

        Assert.Equal(0u, address % sizeof(uint));
    }

    [Fact]
    public void WhenAShaderIsCookedForVulkan_ThenEachPixelCanHaveATextureOfItsOwn()
    {
        var path = Path.Combine(CookedAssets.Folder, "shaders/vulkan/image.shader");
        Assert.SkipUnless(DotNetFile.Exists(path), "The shaders aren't cooked for Vulkan.");

        var capabilities = ReadCapabilities(DotNetFile.ReadAllBytes(path));

        Assert.Contains(SampledImageArrayNonUniformIndexing, capabilities);
    }

    [Fact]
    public void WhenAMissingShaderIsRead_ThenItIsLoggedAndHasNoBytes()
    {
        Gpu.AreTestsWithoutGpu = false;

        var shader = GpuShader.ReadFromFile("Shaders/Missing.shader"u8);
        var length = shader.Bytes.Length;
        shader.Destroy();

        Assert.Equal(0, length);
        var message = Assert.Single(LogMessages.Messages);
        Assert.Contains("Shaders/Missing.shader", message, StringComparison.Ordinal);
        Assert.Contains("isn't cooked", message, StringComparison.Ordinal);
        Assert.Contains("Assetyard -- cook", message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAShaderIsMadeFromBytes_ThenItHasACopyOfThem()
    {
        byte[] bytes = [1, 2, 3];

        var shader = GpuShader.FromBytes(bytes);
        bytes[0] = 4;
        var isAlive = shader.IsAlive;
        var copied = shader.Bytes.ToArray();
        shader.Destroy();

        Assert.True(isAlive);
        Assert.Equal((byte[])[1, 2, 3], copied);
    }

    [Fact]
    public void GivenADestroyedShader_WhenItIsDestroyedAgain_ThenItsMemoryIsFreedOnce()
    {
        var firstOnThisThread = GpuShader.FromBytes([1, 2, 3]);
        firstOnThisThread.Destroy();
        var liveCount = Memory.Allocator.LiveCount;
        var shader = GpuShader.FromBytes([1, 2, 3]);
        shader.Destroy();

        shader.Destroy();

        Assert.False(shader.IsAlive);
        Assert.True(shader.Bytes.IsEmpty);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACopyOfADestroyedShader_WhenItsBytesAreRead_ThenItIsNotAliveAndTheCheckFails()
    {
        var shader = GpuShader.FromBytes([1, 2, 3]);
        var copy = shader;
        shader.Destroy();

        var isEmpty = copy.Bytes.IsEmpty;

        Assert.False(copy.IsAlive);
        Assert.True(isEmpty);
        Assert.Contains("after it was destroyed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAShaderWasNeverMade_ThenItIsNotAliveAndHasNoBytes()
    {
        var shader = default(GpuShader);

        Assert.False(shader.IsAlive);
        Assert.True(shader.Bytes.IsEmpty);
        shader.Destroy();
    }

    [Fact]
    public void WhenAShaderWithATooLongPathIsRead_ThenItIsLoggedAndHasNoBytes()
    {
        Gpu.AreTestsWithoutGpu = false;
        var path = new byte[File.MaximumPathLength];
        path.AsSpan().Fill((byte)'a');

        var shader = GpuShader.ReadFromFile(path);
        var length = shader.Bytes.Length;
        shader.Destroy();

        Assert.Equal(0, length);
        Assert.Contains("is longer than", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static List<uint> ReadCapabilities(byte[] shader)
    {
        ReadOnlySpan<uint> words;
        unsafe
        {
            words = MemoryMarshal.Cast<byte, uint>(shader);
        }

        var capabilities = new List<uint>();
        for (var i = HeaderWordCount; words[i] == CapabilityInstruction; i += 2)
        {
            capabilities.Add(words[i + 1]);
        }

        return capabilities;
    }
}
