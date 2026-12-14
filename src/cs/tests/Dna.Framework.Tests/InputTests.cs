// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputTests : IDisposable
{
    public InputTests()
    {
        LogMessages.Capture();
        Input.Reset();
    }

    public void Dispose()
    {
        Input.Reset();
        LogMessages.Release();
    }

    [Fact]
    public void EventsComeInOrderInTheNextFrame()
    {
        Input.SetKey(Key.Space, true);
        Input.SetMouseButton(MouseButton.Left, true);
        Input.SetKey(Key.Space, false);
        Assert.False(Input.PollEvent(out _));

        Input.BeginFrame();
        Input.SetKey(Key.W, true);

        AssertKey(InputEventType.KeyDown, Key.Space);
        AssertMouseButton(InputEventType.MouseButtonDown, MouseButton.Left);
        AssertKey(InputEventType.KeyUp, Key.Space);
        Assert.False(Input.PollEvent(out _));

        Input.BeginFrame();

        AssertKey(InputEventType.KeyDown, Key.W);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void AHeldKeyRepeats()
    {
        Input.RepeatKey(Key.A);
        Input.SetKey(Key.A, true);
        Input.SetKey(Key.A, true);
        Input.RepeatKey(Key.A);
        Input.BeginFrame();

        AssertKey(InputEventType.KeyDown, Key.A);
        AssertKey(InputEventType.KeyRepeat, Key.A);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void EventsThatArentPolledAreKept()
    {
        Input.SetKey(Key.A, true);
        Input.SetKey(Key.A, false);
        Input.BeginFrame();
        AssertKey(InputEventType.KeyDown, Key.A);

        Input.SetKey(Key.B, true);
        Input.BeginFrame();

        AssertKey(InputEventType.KeyUp, Key.A);
        AssertKey(InputEventType.KeyDown, Key.B);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void LosingTheFocusReleasesEverything()
    {
        Input.SetKey(Key.LeftShift, true);
        Input.SetMouseButton(MouseButton.Right, true);
        Input.BeginFrame();
        AssertKey(InputEventType.KeyDown, Key.LeftShift);
        AssertMouseButton(InputEventType.MouseButtonDown, MouseButton.Right);

        Input.ReleaseAll();
        Input.BeginFrame();

        AssertKey(InputEventType.KeyUp, Key.LeftShift);
        AssertMouseButton(InputEventType.MouseButtonUp, MouseButton.Right);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void MouseMovesWithNothingInBetweenAreOneEvent()
    {
        Input.MoveMouse(new Vector2(10, 20), new Vector2(3, 4));
        Input.MoveMouse(new Vector2(11, 19), new Vector2(1, -1));
        Input.SetMouseButton(MouseButton.Left, true);
        Input.MoveMouse(new Vector2(12, 19), new Vector2(1, 0));
        Input.TurnMouseWheel(new Vector2(0, 1));
        Input.TurnMouseWheel(new Vector2(0, 0.5f));
        Input.BeginFrame();
        Input.MoveMouse(new Vector2(13, 19), new Vector2(1, 0));

        AssertMove(new Vector2(11, 19), new Vector2(4, 3));
        Assert.True(Input.PollEvent(out var press));
        Assert.Equal(InputEventType.MouseButtonDown, press.Type);
        Assert.Equal(new Vector2(11, 19), press.MousePosition);
        AssertMove(new Vector2(12, 19), new Vector2(1, 0));
        Assert.True(Input.PollEvent(out var wheel));
        Assert.Equal(InputEventType.MouseWheel, wheel.Type);
        Assert.Equal(new Vector2(0, 1.5f), wheel.MouseWheel);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void EveryKeyIsItsOwn()
    {
        var keys = Enum.GetValues<Key>().Where(static key => key != Key.None).ToArray();
        foreach (var key in keys)
        {
            Input.SetKey(key, true);
        }

        Input.SetKey(Key.None, true);
        Input.BeginFrame();

        Assert.All(keys, static key => AssertKey(InputEventType.KeyDown, key));
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void ReleasesAreNeverLost()
    {
        Input.SetKey(Key.W, true);
        Input.SetMouseButton(MouseButton.Left, true);
        for (var i = 0; i < InputEventBuffer.Length; i++)
        {
            Input.RepeatKey(Key.W);
        }

        Input.SetKey(Key.A, true);
        Input.SetKey(Key.A, false);
        Input.SetKey(Key.W, false);
        Input.SetMouseButton(MouseButton.Left, false);
        Input.BeginFrame();

        Input.BeginFrame();

        Assert.Contains("Input events are being lost", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        var last = default(InputEvent);
        var beforeLast = default(InputEvent);
        var count = 0;
        while (Input.PollEvent(out var inputEvent))
        {
            Assert.NotEqual(Key.A, inputEvent.Key);
            beforeLast = last;
            last = inputEvent;
            count++;
        }

        Assert.Equal(InputEventBuffer.Length, count);
        Assert.Equal(InputEventType.KeyUp, beforeLast.Type);
        Assert.Equal(Key.W, beforeLast.Key);
        Assert.Equal(InputEventType.MouseButtonUp, last.Type);
    }

    [Fact]
    public void AKeyWhosePressWasLostWorksAgainLater()
    {
        for (var i = 0; i < InputEventBuffer.Length; i++)
        {
            Input.SetKey(Key.B, (i & 1) == 0);
        }

        Input.SetKey(Key.A, true);
        Input.SetKey(Key.A, false);
        Input.BeginFrame();
        while (Input.PollEvent(out _))
        {
        }

        Input.SetKey(Key.A, true);
        Input.BeginFrame();

        AssertKey(InputEventType.KeyDown, Key.A);
    }

    [Fact]
    public void InputMakesNoGarbage()
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            Input.SetKey(Key.A, (i & 1) == 0);
            Input.MoveMouse(Vector2.One, Vector2.One);
            Input.BeginFrame();
            while (Input.PollEvent(out _))
            {
            }
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static void AssertKey(
        InputEventType type,
        Key key)
    {
        Assert.True(Input.PollEvent(out var inputEvent));
        Assert.Equal(type, inputEvent.Type);
        Assert.Equal(key, inputEvent.Key);
    }

    private static void AssertMouseButton(
        InputEventType type,
        MouseButton button)
    {
        Assert.True(Input.PollEvent(out var inputEvent));
        Assert.Equal(type, inputEvent.Type);
        Assert.Equal(button, inputEvent.MouseButton);
    }

    private static void AssertMove(
        Vector2 position,
        Vector2 movement)
    {
        Assert.True(Input.PollEvent(out var inputEvent));
        Assert.Equal(InputEventType.MouseMove, inputEvent.Type);
        Assert.Equal(position, inputEvent.MousePosition);
        Assert.Equal(movement, inputEvent.MouseMovement);
    }
}
