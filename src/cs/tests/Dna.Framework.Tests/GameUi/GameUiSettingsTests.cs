// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class GameUiSettingsTests : IDisposable
{
    private static readonly GpuViewport Area = new()
    {
        Position = new Vector2(100, 50),
        Size = new Vector2(1000, 800)
    };

    public void Dispose()
    {
        Audio.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Fact]
    public void WhenNothingWasSet_ThenTheSafeAreaLeavesATwentiethAtEachEdge()
    {
        InitializeOrSkip();

        var safeArea = GameUi.GetSafeArea(Area);

        AssertIsNear(new Vector2(150, 90), safeArea.Position);
        AssertIsNear(new Vector2(900, 720), safeArea.Size);
    }

    [Theory]
    [InlineData(0, 80)]
    [InlineData(85, 85)]
    [InlineData(999, 100)]
    public void WhenTheSafeAreaIsSet_ThenItIsFromEightyToAHundredPercent(float percent, float expected)
    {
        InitializeOrSkip();

        GameUi.SafeAreaPercent = percent;

        Assert.Equal(expected, GameUi.SafeAreaPercent);
    }

    [Fact]
    public void GivenAWholeScreen_WhenTheSafeAreaIsReset_ThenItIsTheDefault()
    {
        InitializeOrSkip();
        GameUi.SafeAreaPercent = 100;

        GameUi.ResetSafeArea();

        Assert.Equal(90, GameUi.SafeAreaPercent);
    }

    [Fact]
    public void GivenTheSafeAreasSlider_WhenItIsHeld_ThenTheMenuMovesOnlyAfterItIsLetGo()
    {
        InitializeOrSkip();
        ShowSafeArea();
        var row = Ui.State.GameScreen.List;
        var railEnd = new Vector2(row.Position.X + row.Size.X - 140, row.Position.Y + 40);
        Send(InputEventType.MouseMove, railEnd);
        Send(InputEventType.MouseButtonDown, railEnd);
        ShowSafeArea();
        ShowSafeArea();
        Assert.True(GameUi.SafeAreaPercent > 95);
        Assert.Equal(row.Position, Ui.State.GameScreen.List.Position);
        Send(InputEventType.MouseButtonUp, railEnd);
        ShowSafeArea();

        ShowSafeArea();

        Assert.True(Ui.State.GameScreen.List.Position.X < row.Position.X);
    }

    [Fact]
    public void GivenTheVolumesSlider_WhenItsStartIsClicked_ThenTheGameIsSilentUntilItIsReset()
    {
        InitializeOrSkip();
        Assert.False(Audio.Initialize(false).IsError);
        Assert.False(ShowVolume());
        var row = Ui.State.GameScreen.List;
        var railStart = new Vector2(row.Position.X + row.Size.X - 398, row.Position.Y + 40);
        Send(InputEventType.MouseMove, railStart);
        Send(InputEventType.MouseButtonDown, railStart);

        var isChanged = ShowVolume() | ShowVolume();

        Assert.True(isChanged);
        Assert.Equal(0, Audio.VolumePercent);
        GameUi.ResetVolume();
        Assert.Equal(100, Audio.VolumePercent);
    }

    [Theory]
    [InlineData(30, 30)]
    [InlineData(60, 60)]
    [InlineData(1, 0)]
    [InlineData(999, 0)]
    public void WhenAFrameRateIsKept_ThenOnlyOneThatThePlayerCanChooseIsUsed(int kept, int expected)
    {
        InitializeOrSkip();

        Game.FrameRateTarget = kept;

        var target = Game.FrameRateTarget;
        GameUi.ResetFrameRate();
        Assert.Equal(expected, target);
        Assert.Equal(0, Game.FrameRateTarget);
    }

    [Fact]
    public void GivenNoDisplay_WhenTheFrameRatesRowIsShown_ThenTheKeyboardStillReachesIt()
    {
        InitializeOrSkip();

        ShowFrameRate();

        Assert.Equal(0, Game.DisplayFrameRate);
        Assert.Equal(Ui.State.GameScreen.FocusedRowId, Ui.State.FocusedId);
        Assert.NotEqual(0u, Ui.State.FocusedId);
    }

    [Theory]
    [InlineData(Key.RightArrow, 60)]
    [InlineData(Key.LeftArrow, 30)]
    public void WhenAnArrowChangesTheFrameRate_ThenTheNextGameHasItToo(Key key, int expected)
    {
        InitializeOrSkip();
        SetTestGameId();
        SetDisplay(true, 120);
        ShowFrameRate();
        ShowFrameRate();
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        _ = Ui.HandleEvent(inputEvent);

        ShowFrameRate();

        var chosen = Game.FrameRateTarget;
        var volume = GameUi.ReadNumber("volume.txt"u8, 90);
        Game.FrameRateTarget = 0;
        GameUi.ReadSettings();
        var read = Game.FrameRateTarget;
        GameUi.ResetFrameRate();
        var reset = GameUi.ReadNumber("frame-rate.txt"u8, 90);
        SetDisplay(false, 0);
        PlayerDataFolder.Delete();
        Assert.Equal(expected, chosen);
        Assert.Equal(expected, read);
        Assert.Equal(90, volume);
        Assert.Equal(0, reset);
    }

    [Theory]
    [InlineData("85", 85)]
    [InlineData("0", 0)]
    [InlineData("", 90)]
    [InlineData("8x", 90)]
    public void GivenAFile_WhenItsNumberIsRead_ThenAFileWithoutOneGivesTheDefault(string text, int expected)
    {
        SetTestGameId();
        Assert.False(Files.Replace(FileFolder.PlayerData, "number.txt"u8, Encoding.UTF8.GetBytes(text)).IsError);

        var number = GameUi.ReadNumber("number.txt"u8, 90);

        PlayerDataFolder.Delete();
        Assert.Equal(expected, number);
    }

    [Fact]
    public void WhenANumberIsWritten_ThenItIsRead()
    {
        SetTestGameId();

        GameUi.WriteNumber("number.txt"u8, 100);

        var number = GameUi.ReadNumber("number.txt"u8, 90);
        PlayerDataFolder.Delete();
        Assert.Equal(100, number);
        Assert.Equal(90, GameUi.ReadNumber("number.txt"u8, 90));
    }

    private static void SetTestGameId()
    {
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    private static void Send(InputEventType type, Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(inputEvent);
    }

    private static void ShowSafeArea()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        GameUi.MenuSafeArea();
        GameUi.EndMenu();
        GameUi.EndScreen();
    }

    private static unsafe void SetDisplay(bool hasWindow, int frameRate)
    {
        _ = Game.HasWindow;
        var game = Memory.GetSharedState<GameSharedState>("Game"u8, out _);
        game->HasWindow = hasWindow;
        game->DisplayFrameRate = frameRate;
    }

    private static void ShowFrameRate()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        GameUi.MenuFrameRate();
        GameUi.EndMenu();
        GameUi.EndScreen();
    }

    private static bool ShowVolume()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        var isChanged = GameUi.MenuVolume();
        GameUi.EndMenu();
        GameUi.EndScreen();
        return isChanged;
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    private static void AssertIsNear(Vector2 expected, Vector2 actual)
    {
        Assert.True((expected - actual).Length() < 0.01f, $"{actual} isn't {expected}.");
    }
}
