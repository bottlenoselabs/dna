// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiMenuTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const float MenuBarHeight = UiSizes.HeaderHeight;

    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(200, 200)
    };

    private static readonly Vector2 Outside = new(250, 250);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private UiRectangle _file;
    private UiRectangle _edit;
    private UiRectangle _open;
    private UiRectangle _disabled;
    private UiRectangle _window;
    private bool _isFileOpen;
    private bool _isEditOpen;
    private bool _isOpenChosen;
    private bool _isDisabledChosen;
    private bool _isSaveChosen;

    private static ReadOnlySpan<byte> LongItemLabel => "Show the whole world"u8;

    private static ReadOnlySpan<byte> MenuBarText => "arenaOS 1.0"u8;

    public UiMenuTests()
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
    public void GivenAClosedMenu_WhenItsTitleIsClickedTwice_ThenItOpensAndCloses()
    {
        InitializeOrSkip();
        ShowBar();
        Assert.False(_isFileOpen);

        Click(Middle(_file));
        ShowBar();
        Assert.True(_isFileOpen);
        ShowBar();
        Assert.True(_isFileOpen);
        Click(Middle(_file));
        ShowBar();

        Assert.False(_isFileOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenMenuOverAWindow_WhenAnItemIsClicked_ThenTheItemSaysSoAndTheMenuCloses()
    {
        InitializeOrSkip();
        OpenFile();
        Assert.True(Contains(_window, Middle(_open)));

        Click(Middle(_open));
        ShowBar();
        Assert.True(_isOpenChosen);
        ShowBar();

        Assert.False(_isFileOpen);
        Assert.False(_isOpenChosen);
        Assert.Equal(0u, Ui.State.FocusedId);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenTheMouseMovesOverAnItem_ThenItIsHighlighted()
    {
        InitializeOrSkip();
        OpenFile();
        Assert.Equal(0u, Ui.State.HighlightedId);

        Move(Middle(_open));
        ShowBar();

        Assert.NotEqual(0u, Ui.State.HighlightedId);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenADisabledItemIsClicked_ThenItIsNotChosenAndTheMenuStaysOpen()
    {
        InitializeOrSkip();
        OpenFile();

        Click(Middle(_disabled));
        ShowBar();
        Assert.False(_isDisabledChosen);
        ShowBar();

        Assert.True(_isFileOpen);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenTheMouseMovesOverAnotherTitle_ThenThatMenuOpensInstead()
    {
        InitializeOrSkip();
        Move(Middle(_edit));
        ShowBar();
        ShowBar();
        Assert.False(_isEditOpen);
        OpenFile();

        Move(Middle(_edit));
        ShowBar();
        ShowBar();

        Assert.False(_isFileOpen);
        Assert.True(_isEditOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAFocusedMenu_WhenDownAndEnterArePressed_ThenItOpensAndTheItemAfterADisabledOneIsChosen()
    {
        InitializeOrSkip();
        ShowBar();
        Assert.True(Down(Key.Tab));
        ShowBar();
        Assert.True(Down(Key.DownArrow));
        ShowBar();
        Assert.True(_isFileOpen);

        Assert.True(Down(Key.DownArrow));
        ShowBar();
        Assert.True(Down(Key.DownArrow));
        ShowBar();
        Assert.True(Down(Key.Enter));
        ShowBar();

        Assert.True(_isSaveChosen);
        Assert.False(_isDisabledChosen);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenRightAndLeftArePressed_ThenTheySwitchMenusAndGoRoundTheBar()
    {
        InitializeOrSkip();
        OpenFile();

        Assert.True(Down(Key.RightArrow));
        ShowBar();
        ShowBar();
        Assert.True(_isEditOpen);
        Assert.True(Down(Key.RightArrow));
        ShowBar();
        ShowBar();
        Assert.True(_isFileOpen);
        Assert.True(Down(Key.LeftArrow));
        ShowBar();
        ShowBar();

        Assert.True(_isEditOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenEscapeIsPressed_ThenItCloses()
    {
        InitializeOrSkip();
        OpenFile();

        Assert.True(Down(Key.Escape));
        ShowBar();

        Assert.False(_isFileOpen);
    }

    [Fact]
    public void GivenAMenuBar_WhenAWindowIsShown_ThenItStaysUnderTheBar()
    {
        InitializeOrSkip();
        ShowBar();

        ShowBar();

        Assert.Equal(MenuBarHeight, _window.Position.Y);
    }

    [Fact]
    public void GivenAWindowUnderTheMenuBar_WhenTheyAreDrawn_ThenTheBarsLineIsOverTheWindowsShadow()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowBar();
        ShowBar();

        var pixels = DrawAndRead();

        var line = new Vector2(Middle(_window).X, MenuBarHeight - 1);
        Assert.Equal(ToPixel(UiColors.Divider), pixels[((int)line.Y * Size) + (int)line.X] & 0xFFFFFF);
    }

    [Fact]
    public void GivenNoMenuBar_WhenAWindowIsShown_ThenItStaysWhereItIs()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        var position = Ui.State.Windows[Ui.State.WindowIndex].Position;
        Ui.EndWindow();

        Assert.Equal(WindowOptions.Position, position);
    }

    [Fact]
    public void GivenACheckedItemWithAShortcut_WhenItsMenuIsDrawn_ThenItHasAMarkAndTheShortcutIsAtTheRight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        OpenFile();
        ShowCheckedMenu(out _, out _);
        ShowCheckedMenu(out var checkedItem, out var uncheckedItem);

        var pixels = DrawAndRead();

        var right = (int)(checkedItem.Position.X + checkedItem.Size.X);
        Assert.True(HasInk(pixels, checkedItem, (int)checkedItem.Position.X, (int)checkedItem.Position.X + 24));
        Assert.False(HasInk(pixels, uncheckedItem, (int)uncheckedItem.Position.X, (int)uncheckedItem.Position.X + 24));
        Assert.True(HasInk(pixels, checkedItem, right - 30, right));
        Assert.False(HasInk(pixels, uncheckedItem, right - 30, right));
    }

    [Fact]
    public void GivenAnItemWithAShortcut_WhenItsMenuIsDrawn_ThenTheShortcutIsInMonoAtTheRight()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        OpenFile();
        ShowCheckedMenu(out _, out _);
        ShowCheckedMenu(out var item, out _);

        var menu = DrawAndRead();

        var shortcutSize = Ui.MeasureText("F1"u8, UiTextStyle.Value);
        var shortcutPosition = item.Position + new Vector2(
            item.Size.X - UiSizes.Space2 - shortcutSize.X,
            (UiSizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2);
        var area = new UiRectangle
        {
            Position = new Vector2(shortcutPosition.X - UiSizes.Space2, item.Position.Y),
            Size = new Vector2(item.Position.X + item.Size.X - shortcutPosition.X + UiSizes.Space2, item.Size.Y)
        };
        UiTestFrame.Begin(Size, Size, 1);
        Ui.AddRectangle(area, UiColors.BackgroundRaised);
        Ui.AddText(
            shortcutPosition,
            "F1"u8,
            UiTextStyle.Value,
            UiColors.TextMuted);
        var expected = DrawAndRead();

        Assert.True(IsSame(menu, expected, area));
    }

    [Fact]
    public void GivenAMenuWithoutCheckableItems_WhenItIsShown_ThenItHasNoCheckColumn()
    {
        InitializeOrSkip();
        OpenFile();

        ShowLongItemMenu(false, out _);
        ShowLongItemMenu(false, out var item);

        var width = UiSizes.Space2 + Ui.MeasureText(LongItemLabel).X + UiSizes.Space2;
        Assert.Equal(width, item.Size.X);
    }

    [Fact]
    public void GivenACheckableItemThatIsUnchecked_WhenItsMenuIsShown_ThenItKeepsTheCheckColumn()
    {
        InitializeOrSkip();
        OpenFile();

        ShowLongItemMenu(true, out _);
        ShowLongItemMenu(true, out var item);

        var width = UiSizes.Space2 + UiSizes.Icon + UiSizes.Space2 + Ui.MeasureText(LongItemLabel).X + UiSizes.Space2;
        Assert.Equal(width, item.Size.X);
    }

    [Fact]
    public void GivenAMenuWithACheckableItem_WhenItIsFirstShown_ThenItFitsItsItems()
    {
        InitializeOrSkip();
        ShowBar();
        Click(Middle(_file));
        ShowLongItemMenu(true, out _);
        Assert.True(Ui.State.Windows[0].IsHidden);

        ShowLongItemMenu(true, out var item);

        ref readonly var popup = ref Ui.State.Windows[0];
        Assert.False(popup.IsHidden);
        Assert.True(popup.Size.X - (UiSizes.Space1 * 2) >= item.Size.X);
    }

    [Fact]
    public void GivenAnOpenMenuThatIsWider_WhenAnotherMenuOpens_ThenItIsNoWiderThanItsOwnItems()
    {
        InitializeOrSkip();
        OpenFile();
        ShowLongItemMenu(false, out _);
        ShowLongItemMenu(false, out var longItem);

        Move(Middle(_edit));
        ShowBar();
        ShowBar();
        ShowBar();

        Assert.True(_isEditOpen);
        Assert.True(Ui.State.Windows[0].Size.X < longItem.Size.X);
    }

    [Fact]
    public void GivenAMenuWithoutCheckableItems_WhenItIsDrawn_ThenItsLabelIsAtThePadding()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        OpenFile();
        ShowLongItemMenu(false, out _);
        ShowLongItemMenu(false, out var item);

        var pixels = DrawAndRead();

        var left = (int)item.Position.X;
        Assert.False(HasInk(pixels, item, left, left + (int)UiSizes.Space2));
        Assert.True(HasInk(pixels, item, left + (int)UiSizes.Space2, left + 24));
    }

    [Fact]
    public void WhenAMenuItemIsAddedOutsideAMenu_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Assert.False(Ui.MenuItem("Item"u8));
        Ui.EndWindow();

        Assert.Contains("Ui.MenuItem goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAMenuBeginsOutsideTheMenuBar_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);

        Assert.False(Ui.BeginMenu("File"u8));

        Assert.Contains("Ui.BeginMenu goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAMenuBar_WhenItsTextIsDrawn_ThenTheTextIsAtItsRightAndOverIt()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        ShowBar();
        ShowBar();
        var withoutText = DrawAndRead();
        ShowBar();
        Ui.AddMenuBarText(MenuBarText, Vector4.One);

        var withText = DrawAndRead();

        var text = GetMenuBarText();
        Assert.False(IsSame(withText, withoutText, text));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoMenuBar_WhenTheMenuBarsTextIsDrawn_ThenItShows()
    {
        TestGpu.SkipUnlessItDraws();
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        var withoutText = DrawAndRead();
        UiTestFrame.Begin(Size, Size, 1);
        Ui.AddMenuBarText(MenuBarText, Vector4.One);

        var withText = DrawAndRead();

        var text = GetMenuBarText();
        Assert.False(IsSame(withText, withoutText, text));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWindow_WhenTheMenuBarsTextIsAddedInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Ui.AddMenuBarText(MenuBarText, Vector4.One);
        Ui.EndWindow();

        Assert.Contains("Ui.AddMenuBarText was called inside a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAWindow_WhenAMenuBarBeginsInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));

        Ui.BeginMenuBar();
        Ui.EndWindow();

        Assert.Contains("Ui.BeginMenuBar was called inside a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAMenuEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Size, Size, 1);
        Ui.BeginMenuBar();

        Ui.EndMenu();
        Ui.EndMenuBar();

        Assert.Contains("Ui.EndMenu was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static UiRectangle GetMenuBarText()
    {
        var width = Ui.MeasureText(MenuBarText).X;
        return new UiRectangle
        {
            Position = new Vector2(Size - UiSizes.Space1 - UiSizes.Space2 - width, 0),
            Size = new Vector2(width, Ui.MenuBarHeight)
        };
    }

    private static Vector2 Middle(in UiRectangle rectangle)
    {
        return rectangle.Position + (rectangle.Size / 2);
    }

    private static bool Contains(in UiRectangle rectangle, Vector2 point)
    {
        var end = rectangle.Position + rectangle.Size;
        return point.X >= rectangle.Position.X && point.Y >= rectangle.Position.Y && point.X < end.X && point.Y < end.Y;
    }

    private static void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Send(InputEventType.MouseButtonDown, position);
        Send(InputEventType.MouseButtonUp, position);
    }

    private static void Move(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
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

    private static bool Down(Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static uint ToPixel(Vector4 color)
    {
        return (uint)MathF.Round(color.X * 255) | ((uint)MathF.Round(color.Y * 255) << 8) | ((uint)MathF.Round(color.Z * 255) << 16);
    }

    private static bool IsSame(
        uint[] pixels,
        uint[] expected,
        in UiRectangle area)
    {
        for (var y = (int)area.Position.Y; y < (int)(area.Position.Y + area.Size.Y); y++)
        {
            for (var x = (int)area.Position.X; x < (int)(area.Position.X + area.Size.X); x++)
            {
                if (pixels[(y * Size) + x] != expected[(y * Size) + x])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool HasInk(
        uint[] pixels,
        in UiRectangle item,
        int left,
        int right)
    {
        var background = ToPixel(UiColors.BackgroundRaised);
        for (var y = (int)item.Position.Y; y < (int)(item.Position.Y + item.Size.Y); y++)
        {
            for (var x = left; x < right; x++)
            {
                if ((pixels[(y * Size) + x] & 0xFFFFFF) != background)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void ShowCheckedMenu(out UiRectangle checkedItem, out UiRectangle uncheckedItem)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Ui.BeginMenuBar();
        Assert.True(Ui.BeginMenu("File"u8));
        var checkedOptions = new UiMenuItemOptions
        {
            IsChecked = true,
            Shortcut = "F1"u8
        };
        _ = Ui.MenuItem("Checked"u8, checkedOptions);
        checkedItem = Ui.State.PopupLayout.LastItem.Rectangle;
        _ = Ui.MenuItem("Unchecked"u8);
        uncheckedItem = Ui.State.PopupLayout.LastItem.Rectangle;
        Ui.EndMenu();
        Ui.EndMenuBar();
    }

    private static void ShowLongItemMenu(bool isCheckable, out UiRectangle item)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Ui.BeginMenuBar();
        Assert.True(Ui.BeginMenu("File"u8));
        _ = Ui.MenuItem(LongItemLabel, new UiMenuItemOptions { IsCheckable = isCheckable });
        item = Ui.State.PopupLayout.LastItem.Rectangle;
        Ui.EndMenu();
        Ui.EndMenuBar();
    }

    private void OpenFile()
    {
        ShowBar();
        Click(Middle(_file));
        ShowBar();
        ShowBar();
        Assert.True(_isFileOpen);
    }

    private void ShowBar()
    {
        UiTestFrame.Begin(Size, Size, 1);
        Ui.BeginMenuBar();
        _isFileOpen = Ui.BeginMenu("File"u8);
        _file = Ui.State.WindowLayout.LastItem.Rectangle;
        _isOpenChosen = false;
        _isDisabledChosen = false;
        _isSaveChosen = false;
        if (_isFileOpen)
        {
            _isOpenChosen = Ui.MenuItem("Open"u8);
            _open = Ui.State.PopupLayout.LastItem.Rectangle;
            _isDisabledChosen = Ui.MenuItem("Disabled"u8, new UiMenuItemOptions { IsDisabled = true });
            _disabled = Ui.State.PopupLayout.LastItem.Rectangle;
            _isSaveChosen = Ui.MenuItem("Save"u8);
            Ui.EndMenu();
        }

        _isEditOpen = Ui.BeginMenu("Edit"u8);
        _edit = Ui.State.WindowLayout.LastItem.Rectangle;
        if (_isEditOpen)
        {
            _ = Ui.MenuItem("Undo"u8);
            Ui.EndMenu();
        }

        Ui.EndMenuBar();
        Assert.True(Ui.BeginWindow("Test"u8, WindowOptions));
        _window = new UiRectangle
        {
            Position = Ui.State.Windows[Ui.State.WindowIndex].Position,
            Size = Ui.State.Windows[Ui.State.WindowIndex].Size
        };
        Ui.EndWindow();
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
    }

    private uint[] DrawAndRead()
    {
        _commandPool.Reset();
        var commands = _commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = _color,
            ClearColor = new Vector4(0, 0, 0, 1)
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
