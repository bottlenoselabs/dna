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
        App.SharedState.IsFullScreenRead = false;
        Audio.Shutdown();
        GameUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Fact]
    public void WhenNothingWasSet_ThenTheSafeAreaLeavesATwentiethAtEachEdge()
    {
        InitializeOrSkip();

        var safeArea = Ui.GetSafeArea(Area);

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
        var row = GameUi.Screen.List;
        var railEnd = new Vector2(row.Position.X + row.Size.X - 140, row.Position.Y + 40);
        Send(InputEventType.MouseMove, railEnd);
        Send(InputEventType.MouseButtonDown, railEnd);
        ShowSafeArea();
        ShowSafeArea();
        Assert.True(GameUi.SafeAreaPercent > 95);
        Assert.Equal(row.Position, GameUi.Screen.List.Position);
        Send(InputEventType.MouseButtonUp, railEnd);
        ShowSafeArea();

        ShowSafeArea();

        Assert.True(GameUi.Screen.List.Position.X < row.Position.X);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenAVolumesSlider_WhenItsStartIsClicked_ThenOnlyThatVolumeIsZeroUntilItIsReset(int row)
    {
        InitializeOrSkip();
        Assert.False(Audio.Initialize(false).IsError);

        _ = ClickVolumesStart(row);

        int[] expected = [100, 100, 100];
        expected[row] = 0;
        Assert.Equal(expected, ReadVolumes());
        ResetVolumes();
        Assert.Equal([100, 100, 100], ReadVolumes());
    }

    [Fact]
    public void GivenTheGamesAndTheEffectsVolumes_WhenTheyAreClicked_ThenTheySayThatTheyChanged()
    {
        InitializeOrSkip();
        Assert.False(Audio.Initialize(false).IsError);

        var isGameChanged = ClickVolumesStart(0);
        var isEffectsChanged = ClickVolumesStart(2);

        Assert.True(isGameChanged);
        Assert.True(isEffectsChanged);
        Assert.False(ShowVolumes());
    }

    [Fact]
    public void WhenTheVolumesAreChanged_ThenTheNextGameHasThemToo()
    {
        InitializeOrSkip();
        Assert.False(Audio.Initialize(false).IsError);
        SetTestGameId();
        SetDisplay(true, 120);
        _ = ClickVolumesStart(1);
        KeptNumbers.Write("volume.txt"u8, 80);
        KeptNumbers.Write("effects-volume.txt"u8, 60);
        Audio.MusicVolumePercent = 100;

        GameUi.ReadSettings();

        var read = ReadVolumes();
        ResetVolumes();
        GameUi.ReadSettings();
        var reset = ReadVolumes();
        SetDisplay(false, 0);
        PlayerDataFolder.Delete();
        Assert.Equal([80, 0, 60], read);
        Assert.Equal([100, 100, 100], reset);
    }

    [Theory]
    [InlineData(30, 30)]
    [InlineData(60, 60)]
    [InlineData(1, 0)]
    [InlineData(999, 0)]
    public void WhenAFrameRateIsKept_ThenOnlyOneThatThePlayerCanChooseIsUsed(int kept, int expected)
    {
        InitializeOrSkip();

        App.FrameRateTarget = kept;

        var target = App.FrameRateTarget;
        GameUi.ResetFrameRate();
        Assert.Equal(expected, target);
        Assert.Equal(0, App.FrameRateTarget);
    }

    [Fact]
    public void GivenNoDisplay_WhenTheFrameRatesRowIsShown_ThenTheKeyboardStillReachesIt()
    {
        InitializeOrSkip();

        ShowFrameRate();

        Assert.Equal(0, App.DisplayFrameRate);
        Assert.Equal(GameUi.Screen.FocusedRowId, Ui.State.FocusedId);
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

        var chosen = App.FrameRateTarget;
        var volume = KeptNumbers.Read("volume.txt"u8, 90);
        App.FrameRateTarget = 0;
        GameUi.ReadSettings();
        var read = App.FrameRateTarget;
        GameUi.ResetFrameRate();
        var reset = KeptNumbers.Read("frame-rate.txt"u8, 90);
        SetDisplay(false, 0);
        PlayerDataFolder.Delete();
        Assert.Equal(expected, chosen);
        Assert.Equal(expected, read);
        Assert.Equal(90, volume);
        Assert.Equal(0, reset);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenAGameIsShownInStudio_ThenItsSettingsHaveNoFullScreen(bool isShownInStudio)
    {
        InitializeOrSkip();
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        var countBefore = Ui.State.Shapes.Count;

        App.SharedState.IsShownInStudio = isShownInStudio;
        GameUi.MenuFullScreen();
        App.SharedState.IsShownInStudio = false;
        var isRowShown = Ui.State.Shapes.Count > countBefore;
        GameUi.EndMenu();
        GameUi.EndScreen();

        Assert.Equal(!isShownInStudio, isRowShown);
    }

    [Fact]
    public void WhenTheRowTurnsFullScreenOn_ThenTheNextGameHasItToo()
    {
        InitializeOrSkip();
        SetTestGameId();
        SetDisplay(true, 120);
        GameUi.ReadSettings();
        ShowFullScreen();
        ShowFullScreen();
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.RightArrow
        };
        _ = Ui.HandleEvent(inputEvent);

        ShowFullScreen();

        var chosen = Display.IsFullScreen;
        ShowFullScreen();
        Display.IsFullScreen = false;
        GameUi.ReadSettings();
        var read = Display.IsFullScreen;
        GameUi.ResetFullScreen();
        ShowFullScreen();
        var reset = KeptNumbers.Read("full-screen.txt"u8, 90);
        SetDisplay(false, 0);
        PlayerDataFolder.Delete();
        Assert.True(chosen);
        Assert.True(read);
        Assert.Equal(0, reset);
    }

    [Fact]
    public void GivenAGameThatWasFullScreen_WhenItStartsInSafeMode_ThenItHasAWindowAndKeepsTheSetting()
    {
        InitializeOrSkip();
        SetTestGameId();
        SetDisplay(true, 120);
        KeptNumbers.Write("full-screen.txt"u8, 1);
        SetSafeMode(true);

        GameUi.ReadSettings();
        ShowFullScreen();

        SetSafeMode(false);
        var isFullScreen = Display.IsFullScreen;
        var kept = KeptNumbers.Read("full-screen.txt"u8, 90);
        SetDisplay(false, 0);
        PlayerDataFolder.Delete();
        Assert.False(isFullScreen);
        Assert.Equal(1, kept);
    }

    [Fact]
    public void GivenAGameThatReadNoSettings_WhenItsWindowFillsTheScreen_ThenNothingIsKept()
    {
        InitializeOrSkip();
        SetTestGameId();
        SetDisplay(true, 120);
        Display.IsFullScreen = true;

        ShowFullScreen();

        var kept = KeptNumbers.Read("full-screen.txt"u8, 90);
        Display.IsFullScreen = false;
        SetDisplay(false, 0);
        PlayerDataFolder.Delete();
        Assert.Equal(90, kept);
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

        var number = KeptNumbers.Read("number.txt"u8, 90);

        PlayerDataFolder.Delete();
        Assert.Equal(expected, number);
    }

    [Fact]
    public void WhenANumberIsWritten_ThenItIsRead()
    {
        SetTestGameId();

        KeptNumbers.Write("number.txt"u8, 100);

        var number = KeptNumbers.Read("number.txt"u8, 90);
        PlayerDataFolder.Delete();
        Assert.Equal(100, number);
        Assert.Equal(90, KeptNumbers.Read("number.txt"u8, 90));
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
        _ = App.HasWindow;
        var state = Memory.GetSharedState<AppSharedState>("App"u8, out _);
        state->HasWindow = hasWindow;
        state->DisplayFrameRate = frameRate;
    }

    private static unsafe void SetSafeMode(bool isSafeMode)
    {
        _ = App.HasWindow;
        Memory.GetSharedState<AppSharedState>("App"u8, out _)->IsSafeMode = isSafeMode;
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

    private static void ShowFullScreen()
    {
        FullScreenSetting.KeepIfChanged();
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        GameUi.MenuFullScreen();
        GameUi.EndMenu();
        GameUi.EndScreen();
    }

    private static bool ShowVolumes()
    {
        UiTestFrame.Begin(1920, 1080, 1);
        GameUi.BeginScreen("Settings"u8);
        GameUi.BeginMenu();
        var isChanged = GameUi.MenuVolume();
        GameUi.MenuMusicVolume();
        isChanged |= GameUi.MenuEffectsVolume();
        GameUi.EndMenu();
        GameUi.EndScreen();
        return isChanged;
    }

    private static bool ClickVolumesStart(int row)
    {
        _ = ShowVolumes();
        _ = ShowVolumes();
        var list = GameUi.Screen.List;
        var railStart = new Vector2(list.Position.X + list.Size.X - 398, list.Position.Y + 40 + (64 * row));
        Send(InputEventType.MouseMove, railStart);
        Send(InputEventType.MouseButtonDown, railStart);
        var isChanged = ShowVolumes() | ShowVolumes();
        Send(InputEventType.MouseButtonUp, railStart);
        return isChanged | ShowVolumes();
    }

    private static int[] ReadVolumes()
    {
        return [Audio.VolumePercent, Audio.MusicVolumePercent, Audio.EffectsVolumePercent];
    }

    private static void ResetVolumes()
    {
        GameUi.ResetVolume();
        GameUi.ResetMusicVolume();
        GameUi.ResetEffectsVolume();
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
