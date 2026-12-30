// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class MemoryAllocatorLinearGpuTests : IDisposable
{
    private const int SizeBytes = 1024;
    private const int Alignment = 256;

    public MemoryAllocatorLinearGpuTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenArraysAreMade_ThenEachHasItsOwnBytesAtAMultipleOf256()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;

        var first = memory.CreateArray<uint>(3);
        var second = memory.CreateArray<uint>(65);
        var third = memory.CreateArray<uint>(1);
        first.AsSpan().Fill(1);
        second.AsSpan().Fill(2);
        third.AsSpan().Fill(3);

        Assert.True(first.IsAlive && second.IsAlive && third.IsAlive);
        Assert.Equal(0UL, first.GpuAddress % Alignment);
        Assert.Equal(first.GpuAddress + Alignment, second.GpuAddress);
        Assert.Equal(second.GpuAddress + (2 * Alignment), third.GpuAddress);
        Assert.Equal([1u, 1u, 1u], first.AsSpan().ToArray());
        Assert.All(second.AsSpan().ToArray(), item => Assert.Equal(2u, item));
        Assert.Equal(3u, third.AsSpan()[0]);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenArgumentsAreMade_ThenTheyAreOneItemWithTheirValues()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;

        var arguments = memory.CreateArguments(new Vector4(1, 2, 3, 4));

        Assert.True(arguments.IsAlive);
        Assert.Equal(1, arguments.Count);
        Assert.Equal(new Vector4(1, 2, 3, 4), arguments.AsSpan()[0]);
    }

    [Fact]
    public void WhenAnArrayFillsTheMemory_ThenItFits()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;

        var array = memory.CreateArray<byte>(SizeBytes);

        Assert.True(array.IsAlive);
        Assert.Equal(SizeBytes, array.Count);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenMemoryInUse_WhenAnArrayIsLargerThanWhatIsLeft_ThenItIsNotAlive()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;
        _ = memory.CreateArray<byte>(1);

        Assert.False(memory.CreateArray<byte>(SizeBytes - Alignment + 1).IsAlive);
        Assert.True(memory.CreateArray<byte>(SizeBytes - Alignment).IsAlive);

        Assert.Contains("has 1 in use, so 769 more don't fit", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenFullMemory_WhenAnEmptyArrayIsMade_ThenItIsAliveAndNothingIsLogged()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;
        _ = memory.CreateArray<byte>(SizeBytes);

        Assert.True(memory.CreateArray<uint>(0).IsAlive);

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenArraysDoNotFit_ThenTheyAreNotAliveAndOneWarningSaysSo()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;

        var tooLarge = memory.CreateArray<byte>(SizeBytes + 1);
        var tooLargeForAnInt = memory.CreateArray<Vector4>(int.MaxValue);
        var arguments = memory.CreateArguments(new Vector4(1));

        Assert.False(tooLarge.IsAlive);
        Assert.True(tooLarge.AsSpan().IsEmpty);
        Assert.Equal(0, tooLarge.GetGpuSpan().Count);
        Assert.False(tooLargeForAnInt.IsAlive);
        Assert.True(arguments.IsAlive);
        var warning = Assert.Single(LogMessages.Messages);
        Assert.Contains("holds 1024 bytes and has 0 in use, so 1025 more don't fit", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenMemoryThatWasFull_WhenTheGpuIsInitializedAgain_ThenItIsLoggedAgain()
    {
        _ = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu.CreateArray<byte>(SizeBytes + 1);
        GpuDevice.Shutdown();

        _ = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu.CreateArray<byte>(SizeBytes + 1);

        Assert.Equal(2, LogMessages.Messages.Count);
    }

    [Fact]
    public void GivenFullMemory_WhenItsPoolIsReset_ThenItsBytesAreUsedAgain()
    {
        var pool = CreatePoolOrSkip(SizeBytes);
        var commands = pool.Begin();
        var before = commands.MemoryGpu.CreateArray<byte>(SizeBytes).GpuAddress;
        commands.End();

        pool.Reset();

        Assert.Equal(before, pool.Begin().MemoryGpu.CreateArray<byte>(SizeBytes).GpuAddress);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenTwoPoolsMakeArrays_ThenTheyDoNotShareBytes()
    {
        var first = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu.CreateArray<uint>(1);
        var second = GpuDevice.CreateCommandPool(SizeBytes).Value.Begin().MemoryGpu.CreateArray<uint>(1);

        first.AsSpan()[0] = 1;
        second.AsSpan()[0] = 2;

        Assert.Equal(1u, first.AsSpan()[0]);
        Assert.NotEqual(first.GpuAddress, second.GpuAddress);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void GivenAPoolWithoutFrameMemory_WhenAnArrayIsMade_ThenItIsNotAlive(int count)
    {
        var pool = CreatePoolOrSkip(0);

        Assert.False(pool.Begin().MemoryGpu.CreateArray<uint>(count).IsAlive);
        Assert.Equal(0, GpuDevice.Heaps.Count);
    }

    [Fact]
    public void WhenAPoolIsMadeWithLessThanNoBytes_ThenItIsAnError()
    {
        _ = CreatePoolOrSkip(0);

        var created = GpuDevice.CreateCommandPool(-1);

        Assert.True(created.IsError);
        Assert.Equal(ErrorCode.OutOfRange, created.Error.Code);
    }

    [Fact]
    public void WhenAPoolIsDestroyed_ThenItsFrameMemoryIsToo()
    {
        var pool = CreatePoolOrSkip(SizeBytes);
        Assert.Equal(1, GpuDevice.Heaps.Count);

        pool.Destroy();

        Assert.Equal(0, GpuDevice.Heaps.Count);
    }

    [Fact]
    public void WhenAnArrayWithLessThanNoItemsIsMade_ThenTheCheckFails()
    {
        var memory = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu;

        Assert.False(memory.CreateArray<uint>(-1).IsAlive);

        Assert.Contains("can't have -1 items", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, -1)]
    [InlineData(0, 5)]
    [InlineData(4, 1)]
    [InlineData(int.MaxValue, 1)]
    public void WhenAPartThatIsNotAllInAnArrayIsAskedFor_ThenTheCheckFails(int start, int count)
    {
        var array = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu.CreateArray<uint>(4);

        var part = array.GetGpuSpan(start, count);

        Assert.Equal(0, part.Count);
        Assert.Equal(0UL, part.Address);
        Assert.Contains("aren't all in it", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAPartOfAnArrayIsAskedFor_ThenItStartsAtItsFirstItem()
    {
        var array = CreatePoolOrSkip(SizeBytes).Begin().MemoryGpu.CreateArray<uint>(4);

        var part = array.GetGpuSpan(1, 3);

        Assert.Equal(3, part.Count);
        Assert.Equal(array.GpuAddress + sizeof(uint), part.Address);
    }

    private static GpuCommandPool CreatePoolOrSkip(long frameMemoryBytes)
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        return GpuDevice.CreateCommandPool(frameMemoryBytes).Value;
    }
}
