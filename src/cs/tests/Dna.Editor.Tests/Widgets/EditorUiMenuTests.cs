// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiMenuTests : IDisposable
{
    private const int Size = 256;
    private const int BytesPerPixel = 4;
    private const float MenuBarHeight = UiSizes.HeaderHeight;

    private static readonly EditorUiWindowOptions WindowOptions = new()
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

    public EditorUiMenuTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        EditorUi.Shutdown();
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
        Assert.Equal(0u, EditorUi.State.HighlightedId);

        Move(Middle(_open));
        ShowBar();

        Assert.NotEqual(0u, EditorUi.State.HighlightedId);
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        var position = EditorUi.State.Windows[EditorUi.State.WindowIndex].Position;
        EditorUi.EndWindow();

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
        EditorUiTestFrame.Begin(Size, Size, 1);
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
        Assert.True(EditorUi.State.Windows[0].IsHidden);

        ShowLongItemMenu(true, out var item);

        ref readonly var popup = ref EditorUi.State.Windows[0];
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
        Assert.True(EditorUi.State.Windows[0].Size.X < longItem.Size.X);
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        Assert.False(EditorUi.MenuItem("Item"u8));
        EditorUi.EndWindow();

        Assert.Contains("EditorUi.MenuItem goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAMenuBeginsOutsideTheMenuBar_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);

        Assert.False(EditorUi.BeginMenu("File"u8));

        Assert.Contains("EditorUi.BeginMenu goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAWindow_WhenAMenuBarBeginsInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));

        EditorUi.BeginMenuBar();
        EditorUi.EndWindow();

        Assert.Contains("EditorUi.BeginMenuBar was called inside a window", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAMenuEndsWithoutABegin_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        EditorUi.BeginMenuBar();

        EditorUi.EndMenu();
        EditorUi.EndMenuBar();

        Assert.Contains("EditorUi.EndMenu was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        EditorUi.BeginMenuBar();
        Assert.True(EditorUi.BeginMenu("File"u8));
        var checkedOptions = new EditorUiMenuItemOptions
        {
            IsChecked = true,
            Shortcut = "F1"u8
        };
        _ = EditorUi.MenuItem("Checked"u8, checkedOptions);
        checkedItem = EditorUi.State.PopupLayout.LastItem.Rectangle;
        _ = EditorUi.MenuItem("Unchecked"u8);
        uncheckedItem = EditorUi.State.PopupLayout.LastItem.Rectangle;
        EditorUi.EndMenu();
        EditorUi.EndMenuBar();
    }

    private static void ShowLongItemMenu(bool isCheckable, out UiRectangle item)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        EditorUi.BeginMenuBar();
        Assert.True(EditorUi.BeginMenu("File"u8));
        _ = EditorUi.MenuItem(LongItemLabel, new EditorUiMenuItemOptions { IsCheckable = isCheckable });
        item = EditorUi.State.PopupLayout.LastItem.Rectangle;
        EditorUi.EndMenu();
        EditorUi.EndMenuBar();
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        EditorUi.BeginMenuBar();
        _isFileOpen = EditorUi.BeginMenu("File"u8);
        _file = EditorUi.State.WindowLayout.LastItem.Rectangle;
        _isOpenChosen = false;
        _isDisabledChosen = false;
        _isSaveChosen = false;
        if (_isFileOpen)
        {
            _isOpenChosen = EditorUi.MenuItem("Open"u8);
            _open = EditorUi.State.PopupLayout.LastItem.Rectangle;
            _isDisabledChosen = EditorUi.MenuItem("Disabled"u8, new EditorUiMenuItemOptions { IsDisabled = true });
            _disabled = EditorUi.State.PopupLayout.LastItem.Rectangle;
            _isSaveChosen = EditorUi.MenuItem("Save"u8);
            EditorUi.EndMenu();
        }

        _isEditOpen = EditorUi.BeginMenu("Edit"u8);
        _edit = EditorUi.State.WindowLayout.LastItem.Rectangle;
        if (_isEditOpen)
        {
            _ = EditorUi.MenuItem("Undo"u8);
            EditorUi.EndMenu();
        }

        EditorUi.EndMenuBar();
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        _window = new UiRectangle
        {
            Position = EditorUi.State.Windows[EditorUi.State.WindowIndex].Position,
            Size = EditorUi.State.Windows[EditorUi.State.WindowIndex].Size
        };
        EditorUi.EndWindow();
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
        Assert.False(EditorUi.Initialize().IsError);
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
