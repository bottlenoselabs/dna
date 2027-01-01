// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiGamepadTests : IDisposable
{
    public UiGamepadTests()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }

    public void Dispose()
    {
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Theory]
    [InlineData(InputEventType.GamepadAdded, 0, true)]
    [InlineData(InputEventType.GamepadButtonDown, 0, true)]
    [InlineData(InputEventType.GamepadStickMove, 0.1f, true)]
    [InlineData(InputEventType.GamepadStickMove, 0, false)]
    [InlineData(InputEventType.GamepadButtonUp, 0, false)]
    public void WhenAGamepadsEventComes_ThenTheGamepadIsUsedUnlessItOnlyLetsGo(
        InputEventType type,
        float x,
        bool isUsed)
    {
        Send(type, 2, x);

        Assert.Equal(isUsed, Ui.IsGamepadUsed);
    }

    [Theory]
    [InlineData(InputEventType.KeyDown, 0, false)]
    [InlineData(InputEventType.KeyUp, 0, true)]
    [InlineData(InputEventType.MouseButtonDown, 0, false)]
    [InlineData(InputEventType.MouseButtonUp, 0, true)]
    [InlineData(InputEventType.MouseMove, 1, false)]
    [InlineData(InputEventType.MouseMove, 0, true)]
    [InlineData(InputEventType.MouseWheel, 1, false)]
    [InlineData(InputEventType.MouseWheel, 0, true)]
    public void GivenAUsedGamepad_WhenAKeyOrTheMouseIsUsed_ThenTheGamepadIsNot(
        InputEventType type,
        float x,
        bool isUsed)
    {
        Send(InputEventType.GamepadButtonDown, 2, 0);

        Send(type, 0, x);

        Assert.Equal(isUsed, Ui.IsGamepadUsed);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void GivenAUsedGamepad_WhenAGamepadIsRemoved_ThenOnlyItsOwnRemovalEndsItsUse(int removed, bool isUsed)
    {
        Send(InputEventType.GamepadAdded, 2, 0);

        Send(InputEventType.GamepadRemoved, removed, 0);

        Assert.Equal(isUsed, Ui.IsGamepadUsed);
    }

    [Fact]
    public void GivenAUsedGamepad_WhenAnotherConnectsAndIsRemoved_ThenTheFirstIsStillUsed()
    {
        Send(InputEventType.GamepadButtonDown, 1, 0);

        Send(InputEventType.GamepadAdded, 2, 0);
        Send(InputEventType.GamepadRemoved, 2, 0);

        Assert.True(Ui.IsGamepadUsed);
    }

    [Fact]
    public void GivenAUsedGamepad_WhenTheUiStartsAgain_ThenTheGamepadIsNotUsed()
    {
        Send(InputEventType.GamepadAdded, 1, 0);
        Ui.Shutdown();

        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);

        Assert.False(Ui.IsGamepadUsed);
    }

    private static void Send(
        InputEventType type,
        int gamepad,
        float x)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Gamepad = gamepad,
            StickPosition = new Vector2(x, 0),
            MouseMovement = new Vector2(x, 0),
            MouseWheel = new Vector2(0, x)
        };
        _ = Ui.HandleEvent(inputEvent);
    }
}
