// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiGameScreenTests : IDisposable
{
    private const int Size = 512;

    private static readonly Vector2 Outside = new(500, 500);

    private bool _isDialogOpen = true;

    public EditorUiGameScreenTests()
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
    public void GivenAGameScreen_WhenADialogWithItsTitleIsCancelled_ThenOnlyTheDialogCloses()
    {
        InitializeOrSkip();
        Assert.False(Show(out _));
        Assert.True(_isDialogOpen);

        Assert.True(PressEscape());
        var isBack = Show(out var isDialogShown);

        Assert.False(isBack);
        Assert.False(isDialogShown);
        Assert.False(_isDialogOpen);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenAGameScreenAfterItsDialogClosed_WhenEscapeIsPressed_ThenTheScreenGoesBack()
    {
        InitializeOrSkip();
        _isDialogOpen = false;
        Assert.False(Show(out _));

        Assert.True(PressEscape());

        Assert.True(Show(out _));
    }

    [Fact]
    public void WhenAWidgetIsShownInAGameScreen_ThenItIsAProblem()
    {
        InitializeOrSkip();
        EditorUiTestFrame.Begin(Size, Size, 1);
        GameUi.BeginScreen("Game"u8);

        _ = EditorUi.Button("Button"u8);

        Assert.Contains(LogMessages.Messages, static message => message.Contains("go between an EditorUi.BeginWindow", StringComparison.Ordinal));
    }

    private bool Show(out bool isDialogShown)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        GameUi.BeginScreen("Game"u8);
        GameUi.BeginMenu();
        _ = GameUi.MenuButton("Play"u8);
        var isBack = GameUi.EndMenu("Back"u8);
        GameUi.EndScreen();
        isDialogShown = EditorUi.BeginDialog("Game"u8, ref _isDialogOpen);
        if (isDialogShown)
        {
            _ = EditorUi.DialogButton("Cancel"u8);
            EditorUi.EndDialog();
        }

        return isBack;
    }

    private static bool PressEscape()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.Escape,
            MousePosition = Outside
        };
        return Ui.HandleEvent(inputEvent);
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
