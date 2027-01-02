// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputActionTableTests
{
    private const int RunLeft = 0;
    private const int RunRight = 1;
    private const int Jump = 2;
    private const int Shoot = 3;

    private InputActionTable _table;

    public InputActionTableTests()
    {
        Add(RunLeft, new InputControl(Key.A));
        Add(RunRight, new InputControl(Key.D));
        Add(Jump, new InputControl(Key.W));
        Add(Jump, new InputControl(GamepadButton.West));
        Add(Jump, new InputControl(GamepadButton.North));
        Add(Shoot, new InputControl(MouseButton.Left));
        Add(Shoot, new InputControl(GamepadButton.RightTrigger));
    }

    [Fact]
    public void WhenAnActionGetsAFreeKey_ThenOnlyItChanges()
    {
        var other = _table.Change(Jump, new InputControl(Key.Space));

        Assert.Equal(-1, other);
        AssertControls("A / D / Space / Left", false);
        AssertControls("- / - / West North / RightTrigger", true);
    }

    [Fact]
    public void WhenAnActionGetsTheKeyOfAnother_ThenTheySwap()
    {
        var other = _table.Change(Jump, new InputControl(Key.D));

        Assert.Equal(RunRight, other);
        AssertControls("A / W / D / Left", false);
    }

    [Fact]
    public void WhenAnActionWithTwoButtonsGetsTheButtonOfAnother_ThenTheOtherGetsItsFirst()
    {
        var other = _table.Change(Jump, new InputControl(GamepadButton.RightTrigger));

        Assert.Equal(Shoot, other);
        AssertControls("- / - / RightTrigger / West", true);
    }

    [Theory]
    [InlineData(GamepadButton.West, "- / - / North / West")]
    [InlineData(GamepadButton.North, "- / - / West / North")]
    public void WhenAnActionGetsOneOfTwoButtons_ThenTheOtherActionKeepsTheRest(GamepadButton button, string controls)
    {
        var other = _table.Change(Shoot, new InputControl(button));

        Assert.Equal(Jump, other);
        AssertControls(controls, true);
    }

    [Theory]
    [InlineData(GamepadButton.West, "- / - / West / RightTrigger")]
    [InlineData(GamepadButton.North, "- / - / North / RightTrigger")]
    public void WhenAnActionGetsItsOwnButton_ThenItHasOnlyThat(GamepadButton button, string controls)
    {
        var other = _table.Change(Jump, new InputControl(button));

        Assert.Equal(-1, other);
        AssertControls(controls, true);
    }

    [Fact]
    public void GivenAnActionWithoutAButton_WhenItGetsTheOnlyOneOfAnother_ThenTheOtherHasNone()
    {
        var other = _table.Change(RunLeft, new InputControl(GamepadButton.RightTrigger));

        Assert.Equal(Shoot, other);
        AssertControls("RightTrigger / - / West North / -", true);
    }

    [Fact]
    public void GivenAHeldKey_WhenAnActionChanges_ThenNoActionIsDown()
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.A
        };
        Assert.True(_table.HandleEvent(inputEvent, false));

        _ = _table.Change(Jump, new InputControl(Key.Space));

        Assert.False(_table.IsDown(RunLeft));
    }

    [Fact]
    public void GivenAHeldKey_WhenControlsAreCopied_ThenNoActionIsDown()
    {
        var defaults = _table;
        var inputEvent = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.A
        };
        Assert.True(_table.HandleEvent(inputEvent, false));

        _table.CopyControls(defaults, false);

        Assert.False(_table.IsDown(RunLeft));
    }

    [Fact]
    public void GivenChangedControls_WhenOneDevicesAreCopied_ThenTheOtherDevicesStay()
    {
        var defaults = _table;
        _ = _table.Change(Jump, new InputControl(Key.D));
        _ = _table.Change(Jump, new InputControl(GamepadButton.South));

        _table.CopyControls(defaults, false);

        AssertControls("A / D / W / Left", false);
        AssertControls("- / - / South / RightTrigger", true);
    }

    private void Add(int action, InputControl control)
    {
        Assert.True(_table.Add(action, control));
    }

    private void AssertControls(string expected, bool isGamepad)
    {
        Assert.Equal(expected, InputActionTableText.Get(_table, isGamepad));
    }
}
