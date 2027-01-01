// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputActionsTests : IDisposable
{
    private InputActions<TestAction> _actions;

    public InputActionsTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Fact]
    public void GivenAnActionWithEachKindOfControl_WhenOneIsPressedAndReleased_ThenTheActionIsDownMeanwhile()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _actions.Add(TestAction.Jump, MouseButton.Right);
        _actions.Add(TestAction.Jump, GamepadButton.West);
        _actions.Add(TestAction.Jump, GamepadButton.North);

        InputEvent[] presses = [Press(Key.W), Press(MouseButton.Right), Press(GamepadButton.West), Press(GamepadButton.North)];
        foreach (var press in presses)
        {
            Assert.True(_actions.HandleEvent(press));
            _actions.EndStep();
            Assert.True(_actions.IsDown(TestAction.Jump));

            Assert.True(_actions.HandleEvent(Release(press)));
            Assert.False(_actions.IsDown(TestAction.Jump));
        }
    }

    [Fact]
    public void GivenControlsWithTheSameNumber_WhenOneIsPressed_ThenOnlyItsOwnActionIsDown()
    {
        _actions.Add(TestAction.Jump, Key.A);
        _actions.Add(TestAction.Shoot, MouseButton.Left);
        _actions.Add(TestAction.Last, GamepadButton.South);

        _ = _actions.HandleEvent(Press(MouseButton.Left));

        Assert.True(_actions.IsDown(TestAction.Shoot));
        Assert.False(_actions.IsDown(TestAction.Jump));
        Assert.False(_actions.IsDown(TestAction.Last));
    }

    [Fact]
    public void GivenTwoControlsAreHeld_WhenOneIsReleased_ThenTheActionIsStillDown()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _actions.Add(TestAction.Jump, Key.Space);
        _ = _actions.HandleEvent(Press(Key.W));
        _ = _actions.HandleEvent(Press(Key.Space));
        _actions.EndStep();

        _ = _actions.HandleEvent(Release(Press(Key.Space)));

        Assert.True(_actions.IsDown(TestAction.Jump));
    }

    [Fact]
    public void GivenAQuickPress_WhenTheStepEnds_ThenTheActionWasDownUntilThen()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _ = _actions.HandleEvent(Press(Key.W));
        _ = _actions.HandleEvent(Release(Press(Key.W)));
        Assert.True(_actions.IsDown(TestAction.Jump));

        _actions.EndStep();

        Assert.False(_actions.IsDown(TestAction.Jump));
    }

    [Fact]
    public void WhenAnotherPartOfTheGameUsedAPress_ThenTheActionIsNotDown()
    {
        _actions.Add(TestAction.Jump, Key.W);

        var isForAction = _actions.HandleEvent(Press(Key.W), true);

        Assert.False(isForAction);
        Assert.False(_actions.IsDown(TestAction.Jump));
    }

    [Fact]
    public void GivenAHeldControl_WhenAnotherPartOfTheGameUsedItsRelease_ThenTheActionIsReleased()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _ = _actions.HandleEvent(Press(Key.W));
        _actions.EndStep();

        _ = _actions.HandleEvent(Release(Press(Key.W)), true);

        Assert.False(_actions.IsDown(TestAction.Jump));
    }

    [Fact]
    public void GivenAHeldControlAndAQuickPress_WhenAllAreReleased_ThenNoActionIsDown()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _actions.Add(TestAction.Shoot, MouseButton.Left);
        _ = _actions.HandleEvent(Press(Key.W));
        _ = _actions.HandleEvent(Press(MouseButton.Left));
        _ = _actions.HandleEvent(Release(Press(MouseButton.Left)));

        _actions.ReleaseAll();

        Assert.False(_actions.IsDown(TestAction.Jump));
        Assert.False(_actions.IsDown(TestAction.Shoot));
    }

    [Fact]
    public void WhenAnEventIsForNoAction_ThenNoActionIsDown()
    {
        _actions.Add(TestAction.Jump, Key.W);

        InputEvent[] events = [Press(Key.S), Press(Key.W) with { Type = InputEventType.KeyRepeat }, default];

        Assert.All(events, inputEvent => Assert.False(_actions.HandleEvent(inputEvent)));
        Assert.False(_actions.IsDown(TestAction.None));
        Assert.False(_actions.IsDown(TestAction.Jump));
    }

    [Fact]
    public void GivenTwoActionsWithOneControl_WhenItIsPressed_ThenBothAreDown()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _actions.Add(TestAction.Last, Key.W);

        _ = _actions.HandleEvent(Press(Key.W));

        Assert.True(_actions.IsDown(TestAction.Jump));
        Assert.True(_actions.IsDown(TestAction.Last));
    }

    [Fact]
    public void GivenTheLastActionWithAllItsControls_WhenItsLastOneIsPressed_ThenItIsDown()
    {
        _actions.Add(TestAction.Last, GamepadButton.West);
        _actions.Add(TestAction.Last, GamepadButton.North);

        _ = _actions.HandleEvent(Press(GamepadButton.North));

        Assert.True(_actions.IsDown(TestAction.Last));
    }

    [Fact]
    public void GivenAnActionWithTwoKeys_WhenAThirdIsAdded_ThenItIsAProblem()
    {
        _actions.Add(TestAction.Jump, Key.W);
        _actions.Add(TestAction.Jump, MouseButton.Right);
        Assert.Empty(FailedChecks.Messages);

        _actions.Add(TestAction.Jump, Key.Space);

        Assert.Contains("was given one more", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.False(_actions.HandleEvent(Press(Key.Space)));
    }

    [Fact]
    public void GivenAnActionWithTwoGamepadButtons_WhenAThirdIsAdded_ThenItIsAProblem()
    {
        _actions.Add(TestAction.Jump, GamepadButton.West);
        _actions.Add(TestAction.Jump, GamepadButton.North);
        Assert.Empty(FailedChecks.Messages);

        _actions.Add(TestAction.Jump, GamepadButton.South);

        Assert.Contains("was given one more", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.False(_actions.HandleEvent(Press(GamepadButton.South)));
    }

    [Fact]
    public void WhenAnActionIsGivenNoKey_ThenItIsAProblem()
    {
        _actions.Add(TestAction.Jump, Key.None);

        Assert.Contains("None instead of a key", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAnActionsNumberIsTooLarge_ThenItIsAProblem()
    {
        _actions.Add(TestAction.TooLarge, Key.W);

        Assert.Contains("from 0 to 15, and this one is 16", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.False(_actions.HandleEvent(Press(Key.W)));
    }

    [Fact]
    public void GivenActionsOfOneByte_WhenAControlIsPressed_ThenOnlyItsOwnActionIsDown()
    {
        var actions = default(InputActions<TestSmallAction>);
        actions.Add(TestSmallAction.Jump, Key.W);
        actions.Add(TestSmallAction.Last, Key.S);

        _ = actions.HandleEvent(Press(Key.S));

        Assert.True(actions.IsDown(TestSmallAction.Last));
        Assert.False(actions.IsDown(TestSmallAction.Jump));
    }

    [Fact]
    public void GivenActionsOfEightBytes_WhenOnesNumberIsTooLarge_ThenItIsAProblemAndTheOthersWork()
    {
        var actions = default(InputActions<TestLargeAction>);
        actions.Add(TestLargeAction.Last, Key.S);

        actions.Add(TestLargeAction.TooLarge, Key.W);

        Assert.Contains("this one is 4294967296", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
        Assert.True(actions.HandleEvent(Press(Key.S)));
        Assert.True(actions.IsDown(TestLargeAction.Last));
    }

    private static InputEvent Press(Key key)
    {
        return new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
    }

    private static InputEvent Press(MouseButton button)
    {
        return new InputEvent
        {
            Type = InputEventType.MouseButtonDown,
            MouseButton = button
        };
    }

    private static InputEvent Press(GamepadButton button)
    {
        return new InputEvent
        {
            Type = InputEventType.GamepadButtonDown,
            GamepadButton = button
        };
    }

    private static InputEvent Release(in InputEvent press)
    {
        var type = press.Type switch
        {
            InputEventType.KeyDown => InputEventType.KeyUp,
            InputEventType.MouseButtonDown => InputEventType.MouseButtonUp,
            _ => InputEventType.GamepadButtonUp
        };
        return press with { Type = type };
    }
}
