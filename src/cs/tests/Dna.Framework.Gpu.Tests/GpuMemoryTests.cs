// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GpuMemoryTests : IDisposable
{
    private const int HeapSize = 4096;
    private const int Side = 64;
    private const int PixelsSize = Side * Side * 4;
    private const byte Untouched = 0xAB;

    public GpuMemoryTests()
    {
        LogMessages.Capture();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(0, HeapSize)]
    [InlineData(HeapSize - 1, 1)]
    [InlineData(HeapSize, 0)]
    public void GivenAHeap_WhenASpanInsideItIsAskedFor_ThenItIsGiven(long offset, int count)
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;

        Assert.Equal(count, heap.GetSpan<byte>(offset, count).Length);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, -1)]
    [InlineData(1, HeapSize)]
    [InlineData(HeapSize, 1)]
    [InlineData(long.MinValue, 1)]
    [InlineData(long.MaxValue, 1)]
    public void GivenAHeap_WhenASpanOutsideItIsAskedFor_ThenItIsRefused(long offset, int count)
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;

        Assert.True(heap.GetSpan<byte>(offset, count).IsEmpty);
        Assert.Contains("which aren't all in it", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAHeap_WhenAGpuSpanInsideItIsAskedFor_ThenItHasItsAddressAndCount()
    {
        const int offset = 256;
        const int count = 3;
        var heap = GpuDevice.CreateHeap(HeapSize).Value;

        var span = heap.GetGpuSpan<ulong>(offset, count);

        Assert.Equal(heap.GpuAddressAt(offset), span.Address);
        Assert.Equal(count, span.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAHeap_WhenAGpuSpanOutsideItIsAskedFor_ThenItIsRefused()
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;

        var span = heap.GetGpuSpan<ulong>(HeapSize - sizeof(ulong), 2);

        Assert.Equal(0UL, span.Address);
        Assert.Equal(0, span.Count);
        Assert.Contains("which aren't all in it", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAGpuSpanIsMeasured_ThenItTakesTheRoomItsShaderStructTakes()
    {
        const int sizeInShader = 16;

        Assert.Equal(sizeInShader, Unsafe.SizeOf<GpuSpan<float>>());
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(HeapSize - sizeof(ulong), true)]
    [InlineData(-1, false)]
    [InlineData(HeapSize - sizeof(ulong) + 1, false)]
    [InlineData(long.MaxValue, false)]
    public void GivenAHeap_WhenAValueIsAskedFor_ThenItIsOnlyGivenInsideTheHeap(long offset, bool isInside)
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;

        Assert.Equal(isInside, !Unsafe.IsNullRef(ref heap.Get<ulong>(offset)));
        Assert.Equal(isInside ? 0 : 1, LogMessages.Messages.Count);
    }

    [Fact]
    public void GivenTooFewBytes_WhenPixelsAreReadIntoThem_ThenTheyAreNotRead()
    {
        var target = GpuDevice.CreateRenderTexture(Side, Side, GpuFormat.Rgba8Unorm).Value;
        var bytes = new byte[PixelsSize];
        Array.Fill(bytes, Untouched);

        target.ReadPixels(bytes.AsSpan(0, PixelsSize - 1));

        Assert.All(bytes, static value => Assert.Equal(Untouched, value));
        Assert.Contains("don't fit", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }
}
