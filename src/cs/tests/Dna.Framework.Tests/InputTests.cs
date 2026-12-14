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
    public void AKeyIsDownUntilItIsReleased()
    {
        Input.SetKey(Key.W, true);
        Assert.False(Input.IsDown(Key.W));

        Input.BeginFrame();
        Assert.True(Input.IsDown(Key.W));
        Assert.False(Input.IsDown(Key.A));

        Input.BeginFrame();
        Assert.True(Input.IsDown(Key.W));

        Input.SetKey(Key.W, false);
        Input.BeginFrame();
        Assert.False(Input.IsDown(Key.W));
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
    public void EventsThatArentPolledAreDropped()
    {
        Input.SetKey(Key.A, true);
        Input.BeginFrame();
        Input.BeginFrame();

        Assert.False(Input.PollEvent(out _));
        Assert.True(Input.IsDown(Key.A));
    }

    [Fact]
    public void EveryKeyIsItsOwn()
    {
        foreach (var key in Enum.GetValues<Key>())
        {
            Input.Reset();
            Input.SetKey(key, true);
            Input.BeginFrame();

            foreach (var other in Enum.GetValues<Key>())
            {
                Assert.Equal(key == other && key != Key.None, Input.IsDown(other));
            }
        }
    }

    [Fact]
    public void LosingTheFocusReleasesEverything()
    {
        Input.SetKey(Key.LeftShift, true);
        Input.SetMouseButton(MouseButton.Right, true);
        Input.BeginFrame();

        Input.ReleaseAll();
        Input.BeginFrame();

        AssertKey(InputEventType.KeyUp, Key.LeftShift);
        AssertMouseButton(InputEventType.MouseButtonUp, MouseButton.Right);
        Assert.False(Input.PollEvent(out _));
        Assert.False(Input.IsDown(Key.LeftShift));
        Assert.False(Input.IsDown(MouseButton.Right));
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
        Assert.Equal(new Vector2(12, 19), Input.MousePosition);
    }

    [Fact]
    public void TooManyEventsInAFrameAreLostButNotWhatIsDown()
    {
        for (var i = 0; i < InputEventBuffer.Length / 2; i++)
        {
            Input.SetKey(Key.A, true);
            Input.SetKey(Key.A, false);
        }

        Input.SetKey(Key.B, true);
        Input.BeginFrame();

        Assert.Contains("input events were lost: 1", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.True(Input.IsDown(Key.B));
        var count = 0;
        while (Input.PollEvent(out _))
        {
            count++;
        }

        Assert.Equal(InputEventBuffer.Length, count);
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

    private static void AssertKey(InputEventType type, Key key)
    {
        Assert.True(Input.PollEvent(out var inputEvent));
        Assert.Equal(type, inputEvent.Type);
        Assert.Equal(key, inputEvent.Key);
    }

    private static void AssertMouseButton(InputEventType type, MouseButton button)
    {
        Assert.True(Input.PollEvent(out var inputEvent));
        Assert.Equal(type, inputEvent.Type);
        Assert.Equal(button, inputEvent.MouseButton);
    }

    private static void AssertMove(Vector2 position, Vector2 movement)
    {
        Assert.True(Input.PollEvent(out var inputEvent));
        Assert.Equal(InputEventType.MouseMove, inputEvent.Type);
        Assert.Equal(position, inputEvent.MousePosition);
        Assert.Equal(movement, inputEvent.MouseMovement);
    }
}
