// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiDialogTests : IDisposable
{
    private const int Size = 512;
    private const int BytesPerPixel = 4;
    private const int DialogIndex = 2;
    private const float DialogPadding = UiSizes.Space4;
    private const float SmallestDialogWidth = 320;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(200, 200)
    };

    private static readonly Vector2 Outside = new(500, 500);

    private GpuTimeline _completion;
    private GpuCommandPool _commandPool;
    private GpuTexture _color;
    private ulong _completionValue;

    private UiRectangle _under;
    private UiRectangle _text;
    private UiRectangle _cancel;
    private UiRectangle _action;
    private StudioUiButtonKind _actionKind = StudioUiButtonKind.Danger;
    private bool _isOpen;
    private bool _isShown;
    private bool _isUnderClicked;
    private bool _isCancelClicked;
    private bool _isActionClicked;
    private bool _isUnderMenuOpen;

    public StudioUiDialogTests()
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
    public void WhenADialogOpens_ThenItIsHiddenInItsFirstFrameThenCenteredOnTheScreen()
    {
        Initialize(isDrawn: false);
        Show();
        _isOpen = true;

        Show();
        Assert.True(_isShown);
        Assert.True(Dialog.IsHidden);
        Show();

        Assert.False(Dialog.IsHidden);
        var centered = (new Vector2(Size) - Dialog.Size) / 2;
        Assert.Equal(new Vector2(MathF.Floor(centered.X), MathF.Floor(centered.Y)), Dialog.Position);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenADialogOpens_ThenItsButtonsAreAtTheBottomRightInTheOrderTheyAreShown()
    {
        Initialize(isDrawn: false);

        Open();

        var contentRight = Dialog.Position.X + Dialog.Size.X - DialogPadding;
        var contentBottom = Dialog.Position.Y + Dialog.Size.Y - DialogPadding;
        Assert.Equal(contentRight, _action.Position.X + _action.Size.X);
        Assert.Equal(contentBottom, _action.Position.Y + _action.Size.Y);
        Assert.Equal(_cancel.Position.X + _cancel.Size.X + UiSizes.Space2, _action.Position.X);
        Assert.Equal(_cancel.Position.Y, _action.Position.Y);
        Assert.Equal(_text.Position.Y + _text.Size.Y + UiSizes.Space4, _cancel.Position.Y);
    }

    [Fact]
    public void WhenADialogOpens_ThenItIsAsWideAsItsWidestPart()
    {
        Initialize(isDrawn: false);

        Open();

        var buttonsWidth = _action.Position.X + _action.Size.X - _cancel.Position.X;
        var widest = Math.Max(Math.Max(_text.Size.X, buttonsWidth), SmallestDialogWidth);
        Assert.Equal(widest + (DialogPadding * 2), Dialog.Size.X);
    }

    [Fact]
    public void GivenAnOpenDialog_WhenOneOfItsButtonsIsClicked_ThenOnlyThatOneSaysSo()
    {
        Initialize(isDrawn: false);
        Open();

        Click(Middle(_action));
        Show();

        Assert.True(_isActionClicked);
        Assert.False(_isCancelClicked);
    }

    [Fact]
    public void GivenAnOpenDialog_WhenAButtonUnderItIsClicked_ThenNothingHappens()
    {
        Initialize(isDrawn: false);
        Open();

        Click(Middle(_under));
        Show();

        Assert.False(_isUnderClicked);
        Assert.True(_isShown);
    }

    [Fact]
    public void WhenADialogOpensAndCloses_ThenTheUiTakesTheMouseAndTheKeysOnlyWhileItIsShown()
    {
        Initialize(isDrawn: false);
        Show();
        Assert.False(Move(Outside));
        Assert.False(Down(Key.A));
        Open();

        Assert.True(Move(Outside));
        Assert.True(Down(Key.A));
        _isOpen = false;
        Show();
        Assert.False(Move(Outside));
        Assert.False(Down(Key.A));
    }

    [Fact]
    public void GivenAnOpenDialog_WhenEscapeIsPressed_ThenItCloses()
    {
        Initialize(isDrawn: false);
        Open();

        Assert.True(Down(Key.Escape));
        Show();

        Assert.False(_isOpen);
        Assert.False(_isShown);
        Assert.False(_isCancelClicked);
    }

    [Fact]
    public void GivenAnOpenDialog_WhenBackspaceIsPressed_ThenItStaysOpen()
    {
        Initialize(isDrawn: false);
        Open();

        Assert.True(Down(Key.Backspace));
        Show();

        Assert.True(_isOpen);
        Assert.True(_isShown);
    }

    [Fact]
    public void GivenAnOpenDialogWithAPrimaryButton_WhenEnterIsPressed_ThenTheButtonHasFocusAndIsClicked()
    {
        Initialize(isDrawn: false);
        _actionKind = StudioUiButtonKind.Primary;
        Open();

        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isActionClicked);
    }

    [Fact]
    public void GivenAnOpenDialogWithoutAPrimaryButton_WhenEnterIsPressed_ThenNothingIsClicked()
    {
        Initialize(isDrawn: false);
        Open();

        Assert.True(Down(Key.Enter));
        Show();

        Assert.False(_isActionClicked);
        Assert.False(_isCancelClicked);
        Assert.False(_isUnderClicked);
    }

    [Fact]
    public void GivenAnOpenDialog_WhenTabIsPressedAgainAndAgain_ThenItGoesRoundTheDialogsButtonsOnly()
    {
        Initialize(isDrawn: false);
        Open();

        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Enter));
        Show();
        Assert.True(_isActionClicked);
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isCancelClicked);
        Assert.False(_isUnderClicked);
    }

    [Fact]
    public void GivenAFocusedWidgetUnderADialog_WhenTheDialogCloses_ThenTheWidgetHasFocusAgain()
    {
        Initialize(isDrawn: false);
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Assert.True(Down(Key.Tab));
        Show();
        Open();

        Assert.True(Down(Key.Escape));
        Show();
        Show();
        Assert.True(Down(Key.Enter));
        Show();

        Assert.True(_isUnderClicked);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenADialogOpens_ThenTheMenuCloses()
    {
        Initialize(isDrawn: false);
        Show();
        RightClick(Middle(_under));
        Show();
        Assert.True(_isUnderMenuOpen);

        Open();

        Assert.False(_isUnderMenuOpen);
    }

    [Fact]
    public void WhenADialogOpens_ThenItsScrimDimsWhatIsUnderIt()
    {
        Initialize(isDrawn: true);
        Show();
        var undimmed = DrawAndRead();

        Open();

        var dimmed = DrawAndRead();

        var x = (int)WindowOptions.Position.X + 5;
        var y = (int)WindowOptions.Position.Y + 100;
        Assert.True(Brightness(dimmed[(y * Size) + x]) < Brightness(undimmed[(y * Size) + x]));
    }

    [Fact]
    public void GivenAWindow_WhenADialogBeginsInIt_ThenItIsAProblem()
    {
        Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var isOpen = true;

        Assert.False(StudioUi.BeginDialog("Dialog"u8, ref isOpen));
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.BeginDialog goes outside", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenADialogInAFrame_WhenASecondOneBegins_ThenItIsAProblem()
    {
        Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        var isOpen = true;
        Assert.True(StudioUi.BeginDialog("First"u8, ref isOpen));
        StudioUi.EndDialog();

        Assert.False(StudioUi.BeginDialog("Second"u8, ref isOpen));

        Assert.Contains("show one at a time", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(StudioUiButtonKind.Danger, StudioUiButtonKind.Primary)]
    [InlineData(StudioUiButtonKind.Primary, StudioUiButtonKind.Danger)]
    public void GivenADialogWithADangerOrAPrimaryButton_WhenTheOtherIsAdded_ThenItIsAProblem(StudioUiButtonKind first, StudioUiButtonKind second)
    {
        Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        var isOpen = true;
        Assert.True(StudioUi.BeginDialog("Destroy it?"u8, ref isOpen));
        var firstOptions = new StudioUiButtonOptions { Kind = first };
        var secondOptions = new StudioUiButtonOptions { Kind = second };
        _ = StudioUi.DialogButton("First"u8, firstOptions);
        Assert.Empty(LogMessages.Messages);

        Assert.False(StudioUi.DialogButton("Second"u8, secondOptions));
        StudioUi.EndDialog();

        Assert.Contains("A dialog with a Danger button has no Primary button", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenADialogButtonIsAddedOutsideADialog_ThenItIsAProblem()
    {
        Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));

        Assert.False(StudioUi.DialogButton("Cancel"u8));
        StudioUi.EndWindow();

        Assert.Contains("StudioUi.DialogButton goes between", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenADialogEndsWithoutABegin_ThenItIsAProblem()
    {
        Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Size, Size, 1);

        StudioUi.EndDialog();

        Assert.Contains("StudioUi.EndDialog was called without", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static ref StudioUiWindow Dialog => ref StudioUi.State.Windows[DialogIndex];

    private static Vector2 Middle(in UiRectangle rectangle)
    {
        return rectangle.Position + (rectangle.Size / 2);
    }

    private static int GetBrightest(uint[] pixels)
    {
        var brightest = 0;
        for (var y = 0; y < (int)StudioUi.MenuBarHeight; y++)
        {
            for (var x = Size / 2; x < Size; x++)
            {
                brightest = Math.Max(brightest, Brightness(pixels[(y * Size) + x]));
            }
        }

        return brightest;
    }

    private static int Brightness(uint pixel)
    {
        return (int)(pixel & 0xFF) + (int)((pixel >> 8) & 0xFF) + (int)((pixel >> 16) & 0xFF);
    }

    private static void Click(Vector2 position)
    {
        _ = Move(position);
        _ = Send(InputEventType.MouseButtonDown, MouseButton.Left, position);
        _ = Send(InputEventType.MouseButtonUp, MouseButton.Left, position);
    }

    private static void RightClick(Vector2 position)
    {
        _ = Move(position);
        _ = Send(InputEventType.MouseButtonDown, MouseButton.Right, position);
        _ = Send(InputEventType.MouseButtonUp, MouseButton.Right, position);
    }

    private static bool Move(Vector2 position)
    {
        return Send(InputEventType.MouseMove, MouseButton.Left, position);
    }

    private static bool Send(
        InputEventType type,
        MouseButton button,
        Vector2 position)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button,
            MousePosition = position
        };
        return Ui.HandleEvent(inputEvent);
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

    private void Open()
    {
        Show();
        _isOpen = true;
        Show();
        Show();
        Assert.True(_isShown);
        Assert.False(Dialog.IsHidden);
    }

    private void Show()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        _isUnderClicked = StudioUi.Button("Under"u8);
        _under = StudioUi.State.WindowLayout.LastItem.Rectangle;
        _isUnderMenuOpen = StudioUi.BeginContextMenu();
        if (_isUnderMenuOpen)
        {
            _ = StudioUi.MenuItem("Open"u8);
            StudioUi.EndContextMenu();
        }

        StudioUi.EndWindow();
        _isCancelClicked = false;
        _isActionClicked = false;
        _isShown = StudioUi.BeginDialog("Destroy it?"u8, ref _isOpen);
        if (!_isShown)
        {
            return;
        }

        StudioUi.Text("It can't be undone."u8, UiTextStyle.Body);
        _text = StudioUi.State.WindowLayout.LastItem.Rectangle;
        _isCancelClicked = StudioUi.DialogButton("Cancel"u8);
        _cancel = StudioUi.State.WindowLayout.LastItem.Rectangle;
        var actionOptions = new StudioUiButtonOptions { Kind = _actionKind };
        _isActionClicked = StudioUi.DialogButton("Destroy"u8, actionOptions);
        _action = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.EndDialog();
    }

    private void Initialize(bool isDrawn)
    {
        StudioUiTestFrame.Initialize(isDrawn);
        if (!isDrawn)
        {
            return;
        }

        _completion = GpuDevice.CreateTimeline().Value;
        _commandPool = GpuDevice.CreateCommandPool().Value;
        _color = GpuDevice.CreateRenderTexture(Size, Size, GpuFormat.Rgba8Unorm).Value;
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
