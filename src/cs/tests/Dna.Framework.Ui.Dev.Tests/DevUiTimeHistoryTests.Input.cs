// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimeHistoryTests
{
    private const uint GameScreenId = 7;
    private const uint GameRowId = 8;

    [Fact]
    public void WhenEventsAreTaken_ThenTheOnesTheMenuDidNotUseAreLeftInOrder()
    {
        InitializeOrSkip();
        ShowAgain();
        Span<InputEvent> events =
        [
            CreateKeyDown(Key.A),
            CreateKeyDown(Key.Grave),
            CreateKeyDown(Key.B),
            CreateKeyDown(Key.Grave),
            CreateKeyDown(Key.C)
        ];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal([Key.A, Key.C], GetKeys(events[..leftCount]));
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAnAppWithoutTheDevUi_WhenEventsAreTaken_ThenAllAreLeft()
    {
        InitializeOrSkip();
        UiTestFrame.Begin(Width, Height, 1);
        Span<InputEvent> events = [CreateKeyDown(Key.Grave), CreateKeyDown(Key.Enter)];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(2, leftCount);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAMenuThatIsNoLongerDrawn_WhenEventsAreTaken_ThenAllAreLeft()
    {
        InitializeOrSkip();
        ShowAgain();
        Span<InputEvent> opening = [CreateKeyDown(Key.Grave)];
        var leftWhileDrawnCount = DevUi.TakeEvents(opening);
        UiTestFrame.Begin(Width, Height, 1);
        Span<InputEvent> events = [CreateKeyDown(Key.Enter)];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(0, leftWhileDrawnCount);
        Assert.Equal(1, leftCount);
    }

    [Fact]
    public void GivenAnAppWithoutTheDevUi_WhenEventsComeBeforeItsFirstUiFrame_ThenAllAreLeft()
    {
        InitializeOrSkip();
        Span<InputEvent> events = [CreateKeyDown(Key.Grave)];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(1, leftCount);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAUiThatStartedAgain_WhenEventsComeBeforeTheDevUiIsDrawn_ThenAllAreLeft()
    {
        InitializeOrSkip();
        ShowAgain();
        DevUi.Shutdown();
        Ui.Shutdown();
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        UiTestFrame.Begin(Width, Height, 1);
        Span<InputEvent> events = [CreateKeyDown(Key.Grave)];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(1, leftCount);
    }

    [Fact]
    public void WhenTheMenusKeyIsHeld_ThenTheMenuStaysOpen()
    {
        InitializeOrSkip();

        _ = Down(Key.Grave);
        _ = Send(InputEventType.KeyRepeat, Key.Grave);

        Assert.True(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenAFrameHasNoImage_ThenTheMenuKeepsTheInput()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        ShowAgain();
        Span<InputEvent> events = [CreateKeyDown(Key.DownArrow)];
        Span<InputEvent> eventsOfTheNextFrame = [CreateKeyDown(Key.Escape)];

        var leftCount = DevUi.TakeEvents(events) + DevUi.TakeEvents(eventsOfTheNextFrame);

        Assert.Equal(0, leftCount);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAnOpenMenuOverAGameScreen_WhenTheMouseIsUsed_ThenTheScreenIsNotUnderTheMouse()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        ShowGameScreen();
        DevUi.Show(GameArea);
        var position = new Vector2(Width / 4f, Height / 2f);

        var isMoveUsed = SendMouse(InputEventType.MouseMove, MouseButton.Left, position);
        var isPressUsed = Click(position);
        var isReleaseUsed = SendMouse(InputEventType.MouseButtonUp, MouseButton.Left, position);
        ShowAgain();

        Assert.True(isMoveUsed);
        Assert.True(isPressUsed);
        Assert.True(isReleaseUsed);
        Assert.Equal(position, Ui.State.MousePosition);
        Assert.NotEqual(0u, Ui.State.LayerUnderMouseId);
        Assert.NotEqual(GameScreenId, Ui.State.LayerUnderMouseId);
    }

    [Fact]
    public void GivenAnOpenMenu_WhenTheMouseMoves_ThenTheGameIsStillToldThatItMoved()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        ShowAgain();
        Span<InputEvent> events = [new() { Type = InputEventType.MouseMove }];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(1, leftCount);
    }

    [Fact]
    public void GivenAKeyThatClosedTheMenu_WhenItIsStillHeld_ThenItsRepeatsTypeNothing()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        ShowAgain();
        FocusTextField();
        var repeat = CreateKeyDown(Key.Grave) with { Type = InputEventType.KeyRepeat };
        Span<InputEvent> events =
        [
            CreateKeyDown(Key.Grave),
            CreateText('`'),
            repeat,
            CreateText('`')
        ];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(0, leftCount);
    }

    [Fact]
    public void GivenAGameScreen_WhenTheMenuIsUsedOverIt_ThenTheScreenKeepsItsFocus()
    {
        InitializeOrSkip();
        ShowGameScreen();
        DevUi.Show(GameArea);
        Ui.State.FocusedId = GameRowId;
        Span<InputEvent> events =
        [
            CreateKeyDown(Key.Grave),
            CreateKeyDown(Key.DownArrow),
            CreateKeyDown(Key.UpArrow),
            CreateKeyDown(Key.Enter),
            CreateKeyDown(Key.Escape)
        ];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(0, leftCount);
        Assert.True(DevUi.State.Menu.IsShown);
        Assert.False(DevUi.State.Menu.IsProfileShown);
        Assert.Equal(GameRowId, Ui.State.FocusedId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAGameScreen_WhenTheDevUiIsDrawn_ThenItIsInTheTopLayer(bool isTimeHistory)
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        if (isTimeHistory)
        {
            _ = Down(Key.Enter);
            _ = Down(Key.Enter);
        }

        ProfiledFrames.MarkNext();
        ProfiledFrames.MarkNext();
        UiTestFrame.Begin(Width, Height, 1);
        DevUi.Show(GameArea);
        var devUiShapeCount = Ui.State.Shapes.Count;
        Ui.BeginLayer(GameScreenId, new UiLayerOptions { Level = UiLayerLevel.Tooltip });
        Ui.AddRectangle(new UiRectangle { Size = Vector2.One }, UiColors.Accent);
        Ui.EndLayer(default);

        var devUiRun = Assert.Single(Ui.State.ShapeRuns.AsSpan().ToArray(), run => run.LayerIndex >= 0 && run.ShapeStart < devUiShapeCount);
        Assert.True(devUiShapeCount > 0);
        Assert.Equal(0, devUiRun.ShapeStart);
        Assert.Equal(UiLayerLevel.Developer, Ui.State.Layers[devUiRun.LayerIndex].Level);
        Assert.Equal(UiLayerLevel.Developer, Enum.GetValues<UiLayerLevel>().Max());
    }

    [Fact]
    public void GivenATimeHistoryWithoutFocus_WhenTheGameIsClicked_ThenNoUiTakesTheClick()
    {
        InitializeOrSkip();
        OpenTimeHistory();
        RunFrame();
        _ = Down(Key.Escape);
        ShowAgain();

        var isTaken = Click(new Vector2(Width / 2f, Height / 2f));

        Assert.False(isTaken);
    }

    [Fact]
    public void GivenAPlayerWhoTypes_WhenTheMenusKeyIsPressed_ThenTheTextFieldGetsIt()
    {
        InitializeOrSkip();
        ShowAgain();
        FocusTextField();
        Span<InputEvent> events = [CreateKeyDown(Key.Grave), CreateText('`')];

        var leftCount = DevUi.TakeEvents(events);

        Assert.Equal(2, leftCount);
        Assert.False(DevUi.State.Menu.IsShown);
    }

    [Fact]
    public void GivenAnOpenMenuOverATextField_WhenKeysTypeText_ThenTheFieldGetsNoneOfIt()
    {
        InitializeOrSkip();
        _ = Down(Key.Grave);
        ShowAgain();
        FocusTextField();
        Span<InputEvent> events =
        [
            CreateKeyDown(Key.A),
            CreateText('a'),
            CreateKeyDown(Key.Grave),
            CreateText('`'),
            CreateKeyDown(Key.B),
            CreateText('b')
        ];

        var left = events[..DevUi.TakeEvents(events)].ToArray();

        Assert.Equal(2, left.Length);
        Assert.Equal(Key.B, left[0].Key);
        Assert.Equal('b', left[1].Character);
    }

    private static void ShowGameScreen()
    {
        UiTestFrame.Begin(Width, Height, 1);
        var options = new UiLayerOptions
        {
            Level = UiLayerLevel.GameScreen,
            IsModal = true
        };
        Ui.BeginLayer(GameScreenId, options);
        Ui.EndLayer(new UiRectangle { Size = new Vector2(Width, Height) });
    }

    private static void FocusTextField()
    {
        Ui.State.FocusedId = GameRowId;
        Ui.State.TextFieldId = GameRowId;
    }

    private static InputEvent CreateKeyDown(Key key)
    {
        return new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
    }

    private static InputEvent CreateText(char character)
    {
        return new InputEvent
        {
            Type = InputEventType.Text,
            Character = character
        };
    }

    private static Key[] GetKeys(ReadOnlySpan<InputEvent> events)
    {
        return [.. events.ToArray().Select(static inputEvent => inputEvent.Key)];
    }
}
