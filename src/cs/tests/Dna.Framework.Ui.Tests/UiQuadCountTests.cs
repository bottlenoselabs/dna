// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiQuadCountTests : IDisposable
{
    private const int Size = 128;
    private const int BytesPerPixel = 4;
    private const int MoreThanTheDefault = 10_000;
    private const int Few = 100;
    private const int OneMoreThanTheLargest = 1_000_001;
    private const uint Red = 0xFF0000FF;
    private const uint White = 0xFFFFFFFF;
    private const uint Black = 0xFF000000;

    private static readonly Color RedColor = new(255, 0, 0);
    private static readonly Color WhiteColor = new(255, 255, 255);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuCommandPool _nextCommandPool;
    private GpuTexture _color;
    private GpuTexture _nextColor;
    private ulong _completionValue;

    public UiQuadCountTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void GivenNoCount_WhenAUiIsInitialized_ThenItHasTheDefault()
    {
        InitializeGpuOrSkip();
        Assert.Equal(0, Ui.MaximumQuadCount);

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);

        Assert.Equal(Ui.DefaultMaximumQuadCount, Ui.MaximumQuadCount);
    }

    [Fact]
    public void GivenACount_WhenAUiIsInitializedAndShutDown_ThenItHasTheCountOnlyUntilThen()
    {
        InitializeGpuOrSkip();

        Assert.False(InitializeUi(MoreThanTheDefault).IsError);
        Assert.Equal(MoreThanTheDefault, Ui.MaximumQuadCount);
        Ui.Shutdown();

        Assert.Equal(0, Ui.MaximumQuadCount);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(OneMoreThanTheLargest)]
    public void GivenACountOutOfRange_WhenAUiIsInitialized_ThenItIsAnError(int maximumQuadCount)
    {
        InitializeGpuOrSkip();

        var initialized = InitializeUi(maximumQuadCount);

        Assert.True(initialized.IsError);
        Assert.Equal(ErrorCode.OutOfRange, initialized.Error.Code);
        Assert.Contains("shapes in a frame", Utf8Strings.ToString(initialized.Error), StringComparison.Ordinal);
        Assert.False(Ui.IsInitialized);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACountAboveTheDefault_WhenThatManyShapesAreDrawn_ThenAllAreDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(MoreThanTheDefault);
        Assert.True(MoreThanTheDefault > Ui.DefaultMaximumQuadCount);
        UiTestFrame.Begin(Size, Size, 1);

        AddPixels(MoreThanTheDefault, RedColor);

        var pixels = DrawAndRead();
        AssertTheFirstPixels(pixels, MoreThanTheDefault, Red);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACount_WhenMoreShapesAreDrawn_ThenTheRestAreLeftOutAndOneWarningSaysTheCount()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        UiTestFrame.Begin(Size, Size, 1);

        AddPixels(Few + 50, RedColor);

        var pixels = DrawAndRead();
        AssertTheFirstPixels(pixels, Few, Red);
        Assert.Contains("100 shapes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFrameWithTooManyShapes_WhenTheNextOneIsDrawn_ThenItHasItsOwnShapes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        UiTestFrame.Begin(Size, Size, 1);
        AddPixels(Few + 50, RedColor);
        _ = DrawAndRead();

        UiTestFrame.Begin(Size, Size, 1);
        AddPixels(Few, WhiteColor);

        var pixels = DrawAndRead();
        AssertTheFirstPixels(pixels, Few, White);
        _ = Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenTwoFramesInFlightAreDrawn_ThenEachKeepsAllOfItsShapes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(MoreThanTheDefault);

        UiTestFrame.Begin(Size, Size, 1);
        AddPixels(MoreThanTheDefault, RedColor);
        var first = Record(_commandPool, _color);
        UiTestFrame.Begin(Size, Size, 1);
        AddPixels(MoreThanTheDefault, WhiteColor);
        var second = Record(_nextCommandPool, _nextColor);
        Submit(first);
        Submit(second);
        _completion.Wait(_completionValue);

        AssertTheFirstPixels(Read(_color), MoreThanTheDefault, Red);
        AssertTheFirstPixels(Read(_nextColor), MoreThanTheDefault, White);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAUiIsDrawnThreeTimesInAFrame_ThenEachDrawKeepsItsOwnShapes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        var commands = _commandPool.Begin();
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _color });
        for (var row = 0; row < 3; row++)
        {
            UiTestFrame.Begin(Size, Size, 1);
            var pixel = new UiRectangle
            {
                Position = new Vector2(0, row),
                Size = Vector2.One
            };
            Ui.AddRectangle(pixel, RedColor);
            Ui.Draw(commands);
        }

        commands.EndRenderPass();
        commands.End();
        Submit(commands);
        _completion.Wait(_completionValue);

        var pixels = Read(_color);
        Assert.Equal(Red, pixels[0]);
        Assert.Equal(Red, pixels[Size]);
        Assert.Equal(Red, pixels[2 * Size]);
    }

    [Fact]
    public void GivenFrameMemoryWithoutRoom_WhenAUiIsDrawn_ThenItIsLeftOutWithOneWarning()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        _commandPool.Destroy();
        _commandPool = GpuDevice.CreateCommandPool(1024).Value;
        UiTestFrame.Begin(Size, Size, 1);
        AddPixels(Few, RedColor);

        var pixels = DrawAndRead();

        AssertTheFirstPixels(pixels, 0, Red);
        Assert.Contains("FrameMemoryGpuBytes", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFrameDrawer_WhenTheNextFrameHasBegunBeforeItDraws_ThenItDrawsItsOwnShapes()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        var commands = _commandPool.Begin();
        UiTestFrame.Begin(Size, Size, 1);
        AddPixels(Few, RedColor);
        var drawer = Ui.CreateFrameDrawer(commands.MemoryGpu);
        UiTestFrame.Begin(Size, Size, 2);
        AddPixels(Few / 2, WhiteColor);

        Draw(commands, drawer);

        AssertTheFirstPixels(Read(_color), Few, Red);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFrameWithoutShapes_WhenItsDrawerAndADefaultOneDraw_ThenNothingIsDrawn()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip(Few);
        var commands = _commandPool.Begin();
        UiTestFrame.Begin(Size, Size, 1);
        var drawer = Ui.CreateFrameDrawer(commands.MemoryGpu);

        Draw(commands, drawer, default);

        AssertTheFirstPixels(Read(_color), 0, Red);
        Assert.Empty(LogMessages.Messages);
    }

    private static void AddPixels(int count, Color color)
    {
        for (var i = 0; i < count; i++)
        {
            var pixel = new UiRectangle
            {
                Position = new Vector2(i % Size, i / Size),
                Size = Vector2.One
            };
            Ui.AddRectangle(pixel, color);
        }
    }

    private static void AssertTheFirstPixels(
        uint[] pixels,
        int count,
        uint color)
    {
        for (var i = 0; i < pixels.Length; i++)
        {
            var expected = i < count ? color : Black;
            Assert.True(expected == pixels[i], $"The pixel {i} is {pixels[i]:X8}, not {expected:X8}.");
        }
    }

    private static GpuCommands Record(GpuCommandPool commandPool, GpuTexture color)
    {
        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = color,
            ClearColor = new Color(0, 0, 0)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        return commands;
    }

    private static uint[] Read(GpuTexture color)
    {
        var pixels = new byte[Size * Size * BytesPerPixel];
        color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }

    private static Result InitializeUi(int maximumQuadCount)
    {
        var options = new UiOptions { MaximumQuadCount = maximumQuadCount };
        return Ui.Initialize(GpuFormat.Rgba8Unorm, options);
    }

    private void InitializeGpuOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private void InitializeOrSkip(int maximumQuadCount)
    {
        InitializeGpuOrSkip();
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _nextCommandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        _nextColor = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(InitializeUi(maximumQuadCount).IsError);
    }

    private void Submit(GpuCommands commands)
    {
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
    }

    private void Draw(GpuCommands commands, params ReadOnlySpan<UiFrameDrawer> drawers)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Color(0, 0, 0)
        };
        commands.BeginRenderPass(renderPass);
        foreach (var drawer in drawers)
        {
            drawer.Draw(commands);
        }

        commands.EndRenderPass();
        commands.End();
        Submit(commands);
        _completion.Wait(_completionValue);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        Submit(Record(_commandPool, _color));
        _completion.Wait(_completionValue);
        return Read(_color);
    }
}
