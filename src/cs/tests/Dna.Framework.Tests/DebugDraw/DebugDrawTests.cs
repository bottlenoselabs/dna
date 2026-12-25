// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class DebugDrawTests : IDisposable
{
    private const int Size = 16;
    private const int BytesPerPixel = 4;
    private const uint White = 0xFFFFFFFF;
    private const uint Red = 0xFF0000FF;
    private const uint Blue = 0xFFFF0000;

    private static readonly Vector4 RedColor = new(1, 0, 0, 1);
    private static readonly Vector4 BlueColor = new(0, 0, 1, 1);
    private static readonly Matrix4x4 PixelsToClip = new(
        2f / Size,
        0,
        0,
        0,
        0,
        2f / Size,
        0,
        0,
        0,
        0,
        1,
        0,
        -1,
        -1,
        0,
        1);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public DebugDrawTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        if (GpuDevice.IsInitialized)
        {
            GpuDevice.WaitIdle();
        }

        DebugDraw.Shutdown();
        _color.Destroy();
        _commandPool.Destroy();
        _completion.Destroy();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenATriangleIsDrawn_ThenItIsFilledWithItsColor()
    {
        InitializeOrSkip(default);
        DebugDraw.AddTriangle(
            new Vector2(0, 0),
            new Vector2(Size, 0),
            new Vector2(0, Size),
            RedColor);

        var pixels = DrawAndRead();

        Assert.Equal(Red, GetPixel(pixels, 2, 13));
        Assert.Equal(White, GetPixel(pixels, 13, 2));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAHalfTransparentColor_WhenASquareIsDrawn_ThenItCoversHalfOfWhatIsUnder()
    {
        InitializeOrSkip(default);
        AddSquare(new Vector4(0, 0, 0, 0.5f));

        var pixels = DrawAndRead();

        var red = GetPixel(pixels, 8, 8) & 0xFF;
        Assert.InRange(red, 126u, 129u);
    }

    [Fact]
    public void WhenALineIsDrawn_ThenItIsTwoPixelsWide()
    {
        InitializeOrSkip(default);
        DebugDraw.AddLine(new Vector2(0, 8), new Vector2(Size, 8), RedColor);

        var pixels = DrawAndRead();

        Assert.Equal(White, GetPixel(pixels, 8, 6));
        Assert.Equal(Red, GetPixel(pixels, 8, 7));
        Assert.Equal(Red, GetPixel(pixels, 8, 8));
        Assert.Equal(White, GetPixel(pixels, 8, 9));
    }

    [Fact]
    public void GivenALineAddedBeforeTriangles_WhenTheyAreDrawn_ThenTheLineIsOverThem()
    {
        InitializeOrSkip(default);
        DebugDraw.AddLine(new Vector2(0, 8), new Vector2(Size, 8), RedColor);
        AddSquare(BlueColor);

        var pixels = DrawAndRead();

        Assert.Equal(Red, GetPixel(pixels, 8, 7));
        Assert.Equal(Blue, GetPixel(pixels, 8, 2));
    }

    [Fact]
    public void GivenShapesThatWereDrawn_WhenTheNextFrameIsDrawn_ThenTheyAreForgotten()
    {
        InitializeOrSkip(default);
        AddSquare(RedColor);
        DebugDraw.AddLine(new Vector2(0, 8), new Vector2(Size, 8), BlueColor);
        Assert.Equal(1, DebugDraw.LineCount);
        Assert.Equal(2, DebugDraw.TriangleCount);
        _ = DrawAndRead();

        var pixels = DrawAndRead();

        Assert.Equal(0, DebugDraw.LineCount);
        Assert.Equal(0, DebugDraw.TriangleCount);
        Assert.All(pixels, pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAMaximumNumberOfLines_WhenMoreAreAdded_ThenTheyAreLeftOutWithOneWarning()
    {
        var options = new DebugDrawOptions
        {
            MaximumLineCount = 1,
            MaximumTriangleCount = 1
        };
        InitializeOrSkip(options);

        for (var i = 0; i < 3; i++)
        {
            DebugDraw.AddLine(Vector2.Zero, Vector2.One, RedColor);
        }

        Assert.Equal(1, DebugDraw.LineCount);
        var warning = Assert.Single(LogMessages.Messages);
        Assert.Contains("DebugDraw.Initialize a larger count", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenDebugDrawIsInitializedWithACountOutOfRange_ThenItIsAnError()
    {
        var options = new DebugDrawOptions { MaximumLineCount = -1 };

        var result = DebugDraw.Initialize(GpuFormat.Rgba8Unorm, options);

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
        Assert.False(DebugDraw.IsInitialized);
    }

    [Fact]
    public void GivenShapesThatWereDrawn_WhenMoreAreDrawn_ThenNoGarbageIsMade()
    {
        InitializeOrSkip(default);
        var commands = _commandPool.Begin();
        BeginRenderPass(commands);
        AddSquareAndDraw(commands);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            AddSquareAndDraw(commands);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Submit(commands);
    }

    private static void AddSquare(Vector4 color)
    {
        DebugDraw.AddTriangle(
            new Vector2(0, 0),
            new Vector2(Size, 0),
            new Vector2(Size, Size),
            color);
        DebugDraw.AddTriangle(
            new Vector2(0, 0),
            new Vector2(Size, Size),
            new Vector2(0, Size),
            color);
    }

    private static void AddSquareAndDraw(GpuCommands commands)
    {
        AddSquare(RedColor);
        DebugDraw.Draw(
            commands,
            PixelsToClip,
            new Vector2(Size));
    }

    private static uint GetPixel(
        uint[] pixels,
        int x,
        int y)
    {
        return pixels[(y * Size) + x];
    }

    private void InitializeOrSkip(in DebugDrawOptions options)
    {
        TestGpu.SkipUnlessItDraws();
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no GPU that DNA can use.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(DebugDraw.Initialize(GpuFormat.Rgba8Unorm, options).IsError);
    }

    private void BeginRenderPass(GpuCommands commands)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(1, 1, 1, 1)
        };
        commands.BeginRenderPass(renderPass);
    }

    private void Submit(GpuCommands commands)
    {
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        _commandPool.Reset();
    }

    private uint[] DrawAndRead()
    {
        var commands = _commandPool.Begin();
        BeginRenderPass(commands);
        DebugDraw.Draw(
            commands,
            PixelsToClip,
            new Vector2(Size));
        Submit(commands);
        var bytes = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(bytes);
        var pixels = new uint[Size * Size];
        Buffer.BlockCopy(bytes, 0, pixels, 0, bytes.Length);
        return pixels;
    }
}
