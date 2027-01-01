// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Display))]
[SupportedOSPlatform("macos")]
public sealed partial class AppleGamepadSlotsTests : IDisposable
{
    private readonly MemoryStack _stack;

    public AppleGamepadSlotsTests()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "GameController is only on a Mac.");
        Assert.True(ObjectiveC.LoadFramework("/System/Library/Frameworks/GameController.framework/GameController"u8));
        Assert.False(Input.Initialize().IsError);
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return;
        }

        AppleGamepads.Shutdown();
        _stack.Destroy();
        Input.Shutdown();
    }

    [Fact]
    public void WhenControllersAreRead_ThenTheFirstFourHaveANumber()
    {
        nint[] controllers = [CreatePressed(), CreatePressed(), CreatePressed(), CreatePressed(), CreatePressed()];

        Read(controllers, true);

        InputEvent[] added = [CreateAdded(1), CreateAdded(2), CreateAdded(3), CreateAdded(4)];
        Assert.Equal([.. added, CreatePress(1), CreatePress(2), CreatePress(3), CreatePress(4)], TakeEvents());
    }

    [Fact]
    public void GivenAControllerThatIsNotAGamepad_WhenControllersAreRead_ThenItHasNoNumber()
    {
        var remote = ObjectiveC.Send(ObjectiveC.Class("GCController"u8), ObjectiveC.Selector("controllerWithMicroGamepad"u8));

        Read([remote, CreatePressed()], true);

        Assert.Equal([CreateAdded(1), CreatePress(1)], TakeEvents());
    }

    [Fact]
    public void GivenTwoControllers_WhenTheFirstIsRemoved_ThenOnlyItIsReleasedAndRemoved()
    {
        var first = CreatePressed();
        var second = CreatePressed();
        Read([first, second], true);
        _ = TakeEvents();

        Read([second], true);

        Assert.Equal([CreateRelease(1), CreateRemoved(1)], TakeEvents());
    }

    [Fact]
    public void GivenARemovedController_WhenAnotherIsAdded_ThenItGetsTheFreeNumber()
    {
        var first = CreatePressed();
        var second = CreatePressed();
        Read([first, second], true);
        Read([second], true);
        _ = TakeEvents();

        Read([second, CreatePressed()], true);

        Assert.Equal([CreateAdded(1), CreatePress(1)], TakeEvents());
    }

    [Fact]
    public void GivenAHeldButton_WhenTheWindowLosesFocus_ThenItIsReleased()
    {
        var controller = CreatePressed();
        Read([controller], true);
        _ = TakeEvents();

        Read([controller], false);

        Assert.Equal([CreateRelease(1)], TakeEvents());
    }

    [Fact]
    public void GivenAWindowWithoutFocus_WhenControllersAreRead_ThenAnotherGamepadsPushedButtonStaysHeld()
    {
        Input.PushEvent(CreatePress(2));

        Read([CreatePressed()], false);

        Assert.Equal([CreatePress(2), CreateAdded(1)], TakeEvents());
    }

    private static void Read(nint[] controllers, bool isFocused)
    {
        var array = ObjectiveC.Send(ObjectiveC.Class("NSMutableArray"u8), ObjectiveC.Selector("array"u8));
        foreach (var controller in controllers)
        {
            ObjectiveC.SendVoid(array, ObjectiveC.Selector("addObject:"u8), controller);
        }

        AppleGamepads.ReadControllers(array, isFocused);
    }

    private static nint CreatePressed()
    {
        var controller = ObjectiveC.Send(ObjectiveC.Class("GCController"u8), ObjectiveC.Selector("controllerWithExtendedGamepad"u8));
        var gamepad = ObjectiveC.Send(controller, GamepadSelectors.ExtendedGamepad);
        SetFloat(ObjectiveC.Send(gamepad, GamepadSelectors.ButtonA), ObjectiveC.Selector("setValue:"u8), 1);
        return controller;
    }

    private static InputEvent CreatePress(int gamepad)
    {
        return CreateSouth(InputEventType.GamepadButtonDown, gamepad);
    }

    private static InputEvent CreateRelease(int gamepad)
    {
        return CreateSouth(InputEventType.GamepadButtonUp, gamepad);
    }

    private static InputEvent CreateSouth(InputEventType type, int gamepad)
    {
        return new InputEvent
        {
            Type = type,
            Gamepad = gamepad,
            GamepadButton = GamepadButton.South
        };
    }

    private static InputEvent CreateAdded(int gamepad)
    {
        return CreateChange(InputEventType.GamepadAdded, gamepad);
    }

    private static InputEvent CreateRemoved(int gamepad)
    {
        return CreateChange(InputEventType.GamepadRemoved, gamepad);
    }

    private static InputEvent CreateChange(InputEventType type, int gamepad)
    {
        return new InputEvent
        {
            Type = type,
            Gamepad = gamepad
        };
    }

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    private static partial void SetFloat(
        nint receiver,
        nint selector,
        float argument0);

    private InputEvent[] TakeEvents()
    {
        return Input.TakeEvents(_stack).AsSpan().ToArray();
    }
}
