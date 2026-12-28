// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[CollectionDefinition(nameof(EditorPlugin), DisableParallelization = true)]
[Collection(nameof(EditorPlugin))]
public sealed class EditorModeTests : IDisposable
{
    private Plugin _editor;

    public EditorModeTests()
    {
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _editor = Plugin.Load<EditorPlugin>().Value;
        PressKey(Key.F1);
    }

    public void Dispose()
    {
        PressKey(Key.F1);
        Assert.False(_editor.HasInput);
        _editor.Destroy();
        Memory.Shutdown();
        TestMemory.InitializeShared();
    }

    [Fact]
    public void WhenTheKeyUnderEscapeIsPressed_ThenTheModeSwitchesWithoutTheKeyReachingTheGame()
    {
        Assert.False(_editor.HasInput);

        Assert.True(PressKey(Key.Grave));
        Assert.True(_editor.HasInput);

        Assert.True(PressKey(Key.Grave));
        Assert.False(_editor.HasInput);
    }

    [Fact]
    public void WhenTheKeyUnderEscapeIsHeld_ThenTheModeSwitchesOnce()
    {
        PressKey(Key.Grave);
        Handle(InputEventType.KeyRepeat, Key.Grave);
        Handle(InputEventType.KeyUp, Key.Grave);

        Assert.True(_editor.HasInput);
    }

    [Fact]
    public void GivenAnEditorWithInput_WhenEscapeIsPressed_ThenItGoesBackToTheGameWithoutReachingIt()
    {
        Assert.False(PressKey(Key.Escape));
        PressKey(Key.Grave);

        Assert.True(PressKey(Key.Escape));

        Assert.False(_editor.HasInput);
        Assert.False(PressKey(Key.Escape));
    }

    [Fact]
    public void GivenAnEditorWithInput_WhenItIsHiddenAndShownAgain_ThenItHasNoInput()
    {
        PressKey(Key.Grave);

        PressKey(Key.F1);
        Assert.False(_editor.HasInput);

        PressKey(Key.Grave);
        Assert.False(_editor.HasInput);

        PressKey(Key.F1);
        Assert.False(_editor.HasInput);
    }

    private bool PressKey(Key key)
    {
        return Handle(InputEventType.KeyDown, key);
    }

    private bool Handle(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return _editor.HandleEvent(inputEvent);
    }
}
