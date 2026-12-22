// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorModeTests : IDisposable
{
    public EditorModeTests()
    {
        PressKey(Key.F1);
    }

    public void Dispose()
    {
        PressKey(Key.F1);
        Assert.False(EditorPlugin.HasInput);
    }

    [Fact]
    public void ATapOfTheLeftAltSwitchesModes()
    {
        Assert.False(EditorPlugin.HasInput);

        TapAlt();
        Assert.True(EditorPlugin.HasInput);

        TapAlt();
        Assert.False(EditorPlugin.HasInput);
    }

    [Theory]
    [InlineData(InputEventType.KeyDown)]
    [InlineData(InputEventType.MouseButtonDown)]
    [InlineData(InputEventType.MouseWheel)]
    [InlineData(InputEventType.FocusLost)]
    public void AltWithAnythingElseIsntATap(InputEventType type)
    {
        Handle(InputEventType.KeyDown, Key.LeftAlt);
        Handle(type, type == InputEventType.KeyDown ? Key.Tab : Key.None);
        Handle(InputEventType.KeyUp, Key.LeftAlt);

        Assert.False(EditorPlugin.HasInput);
    }

    [Fact]
    public void MovingTheMouseOrHoldingAKeyDoesntCancelATap()
    {
        Handle(InputEventType.KeyDown, Key.D);
        Handle(InputEventType.KeyDown, Key.LeftAlt);
        Handle(InputEventType.KeyRepeat, Key.D);
        Handle(InputEventType.MouseMove, Key.None);
        Handle(InputEventType.KeyUp, Key.LeftAlt);

        Assert.True(EditorPlugin.HasInput);
    }

    [Fact]
    public void EscapeGoesBackToTheGameWithoutReachingIt()
    {
        Assert.False(PressKey(Key.Escape));
        TapAlt();

        Assert.True(PressKey(Key.Escape));

        Assert.False(EditorPlugin.HasInput);
        Assert.False(PressKey(Key.Escape));
    }

    [Fact]
    public void AHiddenEditorHasNoInput()
    {
        TapAlt();
        PressKey(Key.F1);
        Assert.False(EditorPlugin.HasInput);

        TapAlt();
        Assert.False(EditorPlugin.HasInput);

        PressKey(Key.F1);
        Assert.False(EditorPlugin.HasInput);
    }

    private static void TapAlt()
    {
        Handle(InputEventType.KeyDown, Key.LeftAlt);
        Handle(InputEventType.KeyUp, Key.LeftAlt);
    }

    private static bool PressKey(Key key)
    {
        return Handle(InputEventType.KeyDown, key);
    }

    private static bool Handle(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return EditorPlugin.HandleEvent(inputEvent);
    }
}
