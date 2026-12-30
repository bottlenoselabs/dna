// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuTextureFileTests : IDisposable
{
    private const int ReadCount = 50;
    private const int Width = 2;
    private const int Height = 3;

    private readonly string _name = "texture-" + Guid.NewGuid().ToString("N") + ".texture";
    private int _readCount;

    public GpuTextureFileTests()
    {
        LogMessages.Capture();
    }

    private string CookedPath => Path.Combine(Shaders.CookedFolder, _name);

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
        System.IO.File.Delete(CookedPath);
    }

    [Fact]
    public void WhenATextureIsRead_ThenItHasTheSizeAndThePixelsOfItsFile()
    {
        InitializeOrSkip();

        var texture = Read(Cook(Width, Height, 10)).Value;

        Assert.Equal(Width, texture.Width);
        Assert.Equal(Height, texture.Height);
        Assert.Equal(GpuFormat.Rgba8Srgb, texture.Format);
        AssertPixels(texture, 10);
    }

    [Theory]
    [InlineData(0, false, true)]
    [InlineData(-1, false, false)]
    [InlineData(1, false, false)]
    [InlineData(0, true, false)]
    public void WhenATextureIsCreatedFromPixels_ThenItNeedsExactlyTheOnesOfItsSize(
        int extraBytes,
        bool hasMipmaps,
        bool isCreated)
    {
        InitializeOrSkip();
        var pixels = Enumerable.Range(1, (Width * Height * 4) + extraBytes).Select(static value => (byte)value).ToArray();
        var options = new GpuTextureOptions
        {
            Width = Width,
            Height = Height,
            Format = GpuFormat.Bgra8Srgb,
            HasMipmaps = hasMipmaps
        };

        var created = GpuTexture.CreateFromPixels(pixels, options);

        Assert.Equal(isCreated, !created.IsError);
        if (isCreated && TestGpu.Draws)
        {
            var read = new byte[pixels.Length];
            created.Value.ReadPixels(read);
            Assert.Equal(pixels, read);
        }
    }

    [Fact]
    public void WhenAFileThatIsNotThereIsRead_ThenItIsAnError()
    {
        InitializeOrSkip();

        Assert.True(GpuTexture.ReadFromFile("Missing.texture"u8).IsError);
    }

    [Fact]
    public void WhenAFileThatIsNotAsLongAsItsSizeSaysIsRead_ThenItIsDamaged()
    {
        InitializeOrSkip();
        var cooked = Cook(Width, Height, 10);

        AssertDamaged([]);
        AssertDamaged(cooked[..7]);
        AssertDamaged(cooked[..^1]);
        AssertDamaged([.. cooked, 0]);
        AssertDamaged(CreateHeader(0, 0));
        AssertDamaged(CreateHeader(-1, -1));
        AssertDamaged(CreateHeader(int.MaxValue, int.MaxValue));
        AssertDamaged(CreateHeader(1 << 16, 1 << 16));
    }

    [Fact]
    public void GivenATexture_WhenItsFileChanges_ThenItGetsItsPixelsAgain()
    {
        InitializeOrSkip();
        var texture = Read(Cook(Width, Height, 10)).Value;
        var gpuId = texture.GpuId;
        var reloadedCount = GpuTextureReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, Cook(Width, Height, 90));

        GpuTextureReloads.Reload();

        Assert.Equal(reloadedCount + 1, GpuTextureReloads.ReloadedCount);
        Assert.Equal(gpuId, texture.GpuId);
        AssertPixels(texture, 90);
        Assert.Contains(_name, Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenTexturesReadOnSeveralThreads_WhenTheirFileChanges_ThenEachIsReloaded()
    {
        InitializeOrSkip();
        System.IO.File.WriteAllBytes(CookedPath, Cook(Width, Height, 10));
        var path = Encoding.UTF8.GetBytes(_name);
        var threads = new System.Threading.Thread[4];
        for (var i = 0; i < threads.Length; i++)
        {
            threads[i] = new System.Threading.Thread(() => ReadManyTimes(path));
            threads[i].Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        var reloadedCount = GpuTextureReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, Cook(Width, Height, 90));

        GpuTextureReloads.Reload();

        Assert.Equal(threads.Length * ReadCount, _readCount);
        Assert.Equal(reloadedCount + _readCount, GpuTextureReloads.ReloadedCount);
    }

    [Fact]
    public void GivenATextureWhoseFileDidNotChange_WhenTexturesAreReloaded_ThenItIsNotReloaded()
    {
        InitializeOrSkip();
        _ = Read(Cook(Width, Height, 10)).Value;
        var reloadedCount = GpuTextureReloads.ReloadedCount;
        System.IO.File.SetLastWriteTimeUtc(CookedPath, DateTime.UtcNow);

        GpuTextureReloads.Reload();

        Assert.Equal(reloadedCount, GpuTextureReloads.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATexture_WhenItsFileHasANewSize_ThenItKeepsItsPixels()
    {
        InitializeOrSkip();
        var texture = Read(Cook(Width, Height, 10)).Value;
        var reloadedCount = GpuTextureReloads.ReloadedCount;

        System.IO.File.WriteAllBytes(CookedPath, Cook(Height, Width, 90));
        GpuTextureReloads.Reload();

        Assert.Equal(reloadedCount, GpuTextureReloads.ReloadedCount);
        Assert.Equal(Width, texture.Width);
        AssertPixels(texture, 10);
        Assert.Contains("start again", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenATexture_WhenItsFileIsDamaged_ThenItKeepsItsPixels()
    {
        InitializeOrSkip();
        var texture = Read(Cook(Width, Height, 10)).Value;
        var reloadedCount = GpuTextureReloads.ReloadedCount;

        System.IO.File.WriteAllBytes(CookedPath, "damaged"u8.ToArray());
        GpuTextureReloads.Reload();

        Assert.Equal(reloadedCount, GpuTextureReloads.ReloadedCount);
        Assert.Equal(Width, texture.Width);
        AssertPixels(texture, 10);
        Assert.Contains("keeps the image from before", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADestroyedTexture_WhenItsFileChanges_ThenItIsNotReloaded()
    {
        InitializeOrSkip();
        Read(Cook(Width, Height, 10)).Value.Destroy();
        var reloadedCount = GpuTextureReloads.ReloadedCount;
        System.IO.File.WriteAllBytes(CookedPath, Cook(Width, Height, 90));

        GpuTextureReloads.Reload();

        Assert.Equal(reloadedCount, GpuTextureReloads.ReloadedCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenThreeTexturesAndOneThatIsDestroyed_WhenTheirFileChangesAndChangesBack_ThenTheOthersAreReloadedTwice()
    {
        InitializeOrSkip();
        var first = Read(Cook(Width, Height, 10)).Value;
        var second = Read(Cook(Width, Height, 10)).Value;
        var third = Read(Cook(Width, Height, 10)).Value;
        second.Destroy();
        var reloadedCount = GpuTextureReloads.ReloadedCount;

        System.IO.File.WriteAllBytes(CookedPath, Cook(Width, Height, 90));
        GpuTextureReloads.Reload();
        System.IO.File.WriteAllBytes(CookedPath, Cook(Width, Height, 10));
        GpuTextureReloads.Reload();

        Assert.Equal(reloadedCount + 4, GpuTextureReloads.ReloadedCount);
        AssertPixels(first, 10);
        AssertPixels(third, 10);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private static byte[] CreateHeader(int width, int height)
    {
        var header = new byte[2 * sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(header, width);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(sizeof(int)), height);
        return header;
    }

    private static byte[] CreatePixels(byte first)
    {
        return [.. Enumerable.Range(first, Width * Height * GpuTexture.BytesPerPixel).Select(static value => (byte)value)];
    }

    private static byte[] Cook(
        int width,
        int height,
        byte first)
    {
        return [.. CreateHeader(width, height), .. CreatePixels(first)];
    }

    private static void AssertPixels(GpuTexture texture, byte first)
    {
        if (!TestGpu.Draws)
        {
            return;
        }

        var pixels = new byte[Width * Height * GpuTexture.BytesPerPixel];
        texture.ReadPixels(pixels);
        Assert.Equal(CreatePixels(first), pixels);
    }

    private void ReadManyTimes(byte[] path)
    {
        for (var i = 0; i < ReadCount; i++)
        {
            if (!GpuTexture.ReadFromFile(path).IsError)
            {
                _ = Interlocked.Increment(ref _readCount);
            }
        }
    }

    private void AssertDamaged(byte[] bytes)
    {
        var read = Read(bytes);
        Assert.True(read.IsError);
        Assert.Equal(ErrorCode.FileDamaged, read.Error.Code);
    }

    private Result<GpuTexture> Read(byte[] bytes)
    {
        System.IO.File.WriteAllBytes(CookedPath, bytes);
        return GpuTexture.ReadFromFile(Encoding.UTF8.GetBytes(_name));
    }
}
