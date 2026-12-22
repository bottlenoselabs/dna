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
    public void TheKeyUnderEscapeSwitchesModesWithoutReachingTheGame()
    {
        Assert.False(EditorPlugin.HasInput);

        Assert.True(PressKey(Key.Grave));
        Assert.True(EditorPlugin.HasInput);

        Assert.True(PressKey(Key.Grave));
        Assert.False(EditorPlugin.HasInput);
    }

    [Fact]
    public void HoldingTheKeySwitchesOnce()
    {
        PressKey(Key.Grave);
        Handle(InputEventType.KeyRepeat, Key.Grave);
        Handle(InputEventType.KeyUp, Key.Grave);

        Assert.True(EditorPlugin.HasInput);
    }

    [Fact]
    public void EscapeGoesBackToTheGameWithoutReachingIt()
    {
        Assert.False(PressKey(Key.Escape));
        PressKey(Key.Grave);

        Assert.True(PressKey(Key.Escape));

        Assert.False(EditorPlugin.HasInput);
        Assert.False(PressKey(Key.Escape));
    }

    [Fact]
    public void AHiddenEditorHasNoInput()
    {
        PressKey(Key.Grave);
        PressKey(Key.F1);
        Assert.False(EditorPlugin.HasInput);

        PressKey(Key.Grave);
        Assert.False(EditorPlugin.HasInput);

        PressKey(Key.F1);
        Assert.False(EditorPlugin.HasInput);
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
