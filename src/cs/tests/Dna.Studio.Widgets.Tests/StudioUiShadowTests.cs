// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiShadowTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const int ProbeSpacing = 5;
    private const int LevelsApart = 3;
    private const uint White = 0xFFFFFFFF;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(60, 40),
        Size = new Vector2(100, 80)
    };

    private static readonly StudioUiWindowOptions SmallWindowOptions = new()
    {
        Position = new Vector2(30, 20),
        Size = new Vector2(50, 40)
    };

    private static readonly StudioUiWindowOptions UnderOptions = new()
    {
        Position = new Vector2(20, 20),
        Size = new Vector2(120, 120)
    };

    private static readonly StudioUiWindowOptions OverOptions = new()
    {
        Position = new Vector2(100, 100),
        Size = new Vector2(100, 100)
    };

    private static readonly StudioUiWindowOptions DropdownWindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(180, 80)
    };

    private static readonly StudioUiWindowOptions FittedWindowOptions = new() { Position = new Vector2(60, 40) };
    private static readonly UiRectangle WindowFrame = GetFrame(WindowOptions.Position, WindowOptions.Size);
    private static readonly UiRectangle CollapsedFrame = GetFrame(WindowOptions.Position, new Vector2(WindowOptions.Size.X, UiSizes.HeaderHeight));
    private static readonly UiRectangle SmallWindowFrame = GetFrame(SmallWindowOptions.Position, SmallWindowOptions.Size);
    private static readonly UiRectangle DropdownWindowFrame = GetFrame(DropdownWindowOptions.Position, DropdownWindowOptions.Size);
    private static readonly UiRectangle ListFrame = new()
    {
        Position = new Vector2(22, 76),
        Size = new Vector2(120, 82)
    };

    private static readonly Vector2 OnTheWindowsArrow = new(74, 54);
    private static readonly Vector2 InTheWindowsTitle = new(140, 50);
    private static readonly Vector2 InTheWindowsBody = new(110, 100);
    private static readonly Vector2 UnderTheWindow = new(110, 124);
    private static readonly Vector2 UnderTheCollapsedWindow = new(110, 72);
    private static readonly Vector2 UnderTheSmallWindowAtTwiceTheScale = new(110, 130);
    private static readonly Vector2 InTheWindowUnderBesideTheOneOver = new(95, 120);
    private static readonly Vector2 InTheWindowOverBesideTheOneUnder = new(145, 145);
    private static readonly Vector2 OnTheDropdown = new(60, 62);
    private static readonly Vector2 RightOfTheList = new(146, 117);
    private static readonly Vector2 InTheWindowBesideTheList = new(150, 80);

    private static Vector2 _mousePosition;

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    public StudioUiShadowTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAWindowIsDrawn_ThenItsShadowIsItsFrameMovedDownAndBlurred()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowWindow(WindowOptions, 1);

        var pixels = DrawAndRead();

        Assert.InRange(GetLevel(pixels, UnderTheWindow), 150, 190);
        AssertShadows(pixels, 1, WindowFrame);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAWindowIsDrawn_ThenItsShadowIsUnderIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowWindow(WindowOptions, 1);

        var pixels = DrawAndRead();

        Assert.True(IsColor(pixels, InTheWindowsTitle, UiColors.BackgroundRaised));
        Assert.True(IsColor(pixels, InTheWindowsBody, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenAWindowOverAnother_WhenTheyAreDrawn_ThenAShadowFallsOnlyOnTheOneUnder()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Under"u8, UnderOptions));
        StudioUi.EndWindow();
        Assert.True(StudioUi.BeginWindow("Over"u8, OverOptions));
        StudioUi.EndWindow();

        var pixels = DrawAndRead();

        Assert.True(IsDarker(pixels, InTheWindowUnderBesideTheOneOver, UiColors.BackgroundPanel));
        Assert.True(IsColor(pixels, InTheWindowOverBesideTheOneUnder, UiColors.BackgroundPanel));
    }

    [Fact]
    public void GivenACollapsedWindow_WhenItIsDrawn_ThenItsShadowIsItsTitles()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowWindow(WindowOptions, 1);
        Click(OnTheWindowsArrow);
        ShowWindow(WindowOptions, 1);
        ShowWindow(WindowOptions, 1);

        var pixels = DrawAndRead();

        Assert.InRange(GetLevel(pixels, UnderTheCollapsedWindow), 150, 220);
        AssertShadows(pixels, 1, CollapsedFrame);
    }

    [Fact]
    public void GivenTwiceTheScale_WhenAWindowIsDrawn_ThenItsShadowGrowsWithTheScale()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowWindow(SmallWindowOptions, 2);

        var pixels = DrawAndRead();

        Assert.InRange(GetLevel(pixels, UnderTheSmallWindowAtTwiceTheScale), 150, 190);
        AssertShadows(pixels, 2, SmallWindowFrame);
    }

    [Fact]
    public void GivenAnOpenList_WhenItIsDrawn_ThenItHasAShadowThatFallsOnItsWindow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        _ = ShowDropdown();
        Click(OnTheDropdown);
        Assert.True(ShowDropdown());
        Assert.True(ShowDropdown());

        var pixels = DrawAndRead();

        Assert.InRange(GetLevel(pixels, RightOfTheList), 150, 235);
        Assert.True(IsDarker(pixels, InTheWindowBesideTheList, UiColors.BackgroundPanel));
        AssertShadows(
            pixels,
            1,
            DropdownWindowFrame,
            ListFrame);
    }

    [Fact]
    public void GivenAWindowThatIsNotShownYet_WhenTheUiIsDrawn_ThenItHasNoShadow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowWindow(FittedWindowOptions, 1);

        var pixels = DrawAndRead();

        Assert.All(pixels, pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAWindow_WhenTheMouseMovesToItsShadow_ThenTheMouseIsNotOnTheUi()
    {
        InitializeOrSkip();
        ShowWindow(WindowOptions, 1);
        ShowWindow(WindowOptions, 1);

        Assert.True(Move(InTheWindowsBody));
        Assert.False(Move(UnderTheWindow));
    }

    [Fact]
    public void GivenAWindowWithAShadow_WhenItIsShown_ThenNoGarbageIsMade()
    {
        InitializeOrSkip();
        ShowWindow(WindowOptions, 1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            ShowWindow(WindowOptions, 1);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static UiRectangle GetFrame(Vector2 position, Vector2 size)
    {
        return new UiRectangle
        {
            Position = position - new Vector2(UiSizes.BorderWidth),
            Size = size + new Vector2(UiSizes.BorderWidth * 2)
        };
    }

    private static void ShowWindow(in StudioUiWindowOptions options, int scale)
    {
        StudioUiTestFrame.Begin(Size, Size, scale);
        if (StudioUi.BeginWindow("Test"u8, options))
        {
            StudioUi.EndWindow();
        }
    }

    private static bool ShowDropdown()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, DropdownWindowOptions));
        var isOpen = StudioUi.BeginDropdown("Count"u8, "One"u8);
        if (isOpen)
        {
            _ = StudioUi.DropdownOption("One"u8, true);
            _ = StudioUi.DropdownOption("Two"u8, false);
            _ = StudioUi.DropdownOption("Three"u8, false);
            StudioUi.EndDropdown();
        }

        StudioUi.EndWindow();
        return isOpen;
    }

    private static bool Move(Vector2 position)
    {
        _mousePosition = position;
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void Click(Vector2 position)
    {
        _ = Move(position);
        var press = new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = MouseButton.Left,
            MousePosition = _mousePosition
        };
        var release = press with
        {
            Type = InputEventType.MouseButtonUp
        };
        _ = Ui.HandleEvent(press);
        _ = Ui.HandleEvent(release);
    }

    private static void AssertShadows(
        uint[] pixels,
        int scale,
        params UiRectangle[] frames)
    {
        for (var y = 0; y < Size; y += ProbeSpacing)
        {
            for (var x = 0; x < Size; x += ProbeSpacing)
            {
                var pixel = new Vector2(x, y);
                if (frames.Any(frame => IsInside(pixel, frame, scale)))
                {
                    continue;
                }

                var light = 1f;
                foreach (var frame in frames)
                {
                    light *= 1 - (UiShadow.Color.W * GetShade(pixel, frame, scale));
                }

                var apart = MathF.Abs(GetLevel(pixels, pixel) - (light * byte.MaxValue));
                Assert.True(apart <= LevelsApart, $"The pixel at {x}, {y} is {GetLevel(pixels, pixel)}, and the design's shadow there is {light * byte.MaxValue:F1}.");
            }
        }
    }

    private static bool IsInside(
        Vector2 pixel,
        in UiRectangle frame,
        int scale)
    {
        var topLeft = frame.Position * scale;
        var bottomRight = topLeft + (frame.Size * scale);
        return pixel.X >= topLeft.X && pixel.Y >= topLeft.Y && pixel.X < bottomRight.X && pixel.Y < bottomRight.Y;
    }

    private static float GetShade(
        Vector2 pixel,
        in UiRectangle frame,
        int scale)
    {
        var deviation = UiShadow.Deviation * scale;
        var radius = UiSizes.RadiusLarge * scale;
        var topLeft = (frame.Position + new Vector2(0, UiShadow.OffsetY)) * scale;
        var bottomRight = topLeft + (frame.Size * scale);
        var shade = 0.0;
        for (var y = (int)topLeft.Y; y < (int)bottomRight.Y; y++)
        {
            for (var x = (int)topLeft.X; x < (int)bottomRight.X; x++)
            {
                if (!IsInRoundRectangle(
                    new Vector2(x + 0.5f, y + 0.5f),
                    topLeft,
                    bottomRight,
                    radius))
                {
                    continue;
                }

                var across = x - pixel.X;
                var down = y - pixel.Y;
                shade += Math.Exp(-((across * across) + (down * down)) / (2.0 * deviation * deviation));
            }
        }

        return (float)(shade / (2 * Math.PI * deviation * deviation));
    }

    private static bool IsInRoundRectangle(
        Vector2 point,
        Vector2 topLeft,
        Vector2 bottomRight,
        float radius)
    {
        var nearestX = Math.Clamp(point.X, topLeft.X + radius, bottomRight.X - radius);
        var nearestY = Math.Clamp(point.Y, topLeft.Y + radius, bottomRight.Y - radius);
        var across = point.X - nearestX;
        var down = point.Y - nearestY;
        return (across * across) + (down * down) <= radius * radius;
    }

    private static float GetLevel(uint[] pixels, Vector2 position)
    {
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        return pixel & 0xFF;
    }

    private static bool IsColor(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var red = (uint)MathF.Round(color.X * 255);
        var green = (uint)MathF.Round(color.Y * 255);
        var blue = (uint)MathF.Round(color.Z * 255);
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        return (pixel & 0xFFFFFF) == (red | (green << 8) | (blue << 16));
    }

    private static bool IsDarker(
        uint[] pixels,
        Vector2 position,
        Vector4 color)
    {
        var pixel = pixels[((int)position.Y * Size) + (int)position.X];
        var isRedDarker = (pixel & 0xFF) < (uint)MathF.Round(color.X * 255);
        var isGreenDarker = ((pixel >> 8) & 0xFF) < (uint)MathF.Round(color.Y * 255);
        var isBlueDarker = ((pixel >> 16) & 0xFF) < (uint)MathF.Round(color.Z * 255);
        return isRedDarker && isGreenDarker && isBlueDarker;
    }

    private void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(1, 1, 1, 1)
        };
        commands.BeginRenderPass(renderPass);
        Ui.Draw(commands);
        commands.EndRenderPass();
        commands.End();
        _completionValue++;
        GpuDevice.Submit(commands, _completion, _completionValue);
        _completion.Wait(_completionValue);
        var pixels = new byte[Size * Size * BytesPerPixel];
        _color.ReadPixels(pixels);
        var result = new uint[Size * Size];
        Buffer.BlockCopy(pixels, 0, result, 0, pixels.Length);
        return result;
    }
}
