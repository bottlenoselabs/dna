// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class InputTests : IDisposable
{
    public InputTests()
    {
        LogMessages.Capture();
        Assert.False(Input.Initialize().IsError);
    }

    public void Dispose()
    {
        Input.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAFrameBegins_ThenTheEventsBeforeItComeInOrder()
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
    public void WhenAKeyRepeats_ThenItOnlyRepeatsWhileItIsHeld()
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
    public void GivenAnEventThatWasNotPolled_WhenTheNextFrameBegins_ThenItIsKept()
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
    public void GivenAHeldKeyAndButton_WhenEverythingIsReleased_ThenBothAreReleased()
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
    public void WhenTheMouseMovesWithNothingInBetween_ThenTheMovesAreOneEvent()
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
    public void WhenEventsArePushed_ThenTheyComeInTheNextFrame()
    {
        Push(InputEventType.KeyDown, Key.Space);
        Push(InputEventType.KeyRepeat, Key.Space);
        Push(InputEventType.KeyUp, Key.Space);
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = new Vector2(30, 40),
            MouseMovement = new Vector2(3, 4)
        };
        Input.PushEvent(move);
        Push(InputEventType.MouseButtonDown, MouseButton.Right);
        Push(InputEventType.MouseButtonUp, MouseButton.Right);
        var turn = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MouseWheel = new Vector2(0, 2)
        };
        Input.PushEvent(turn);
        Assert.False(Input.PollEvent(out _));

        Input.BeginFrame();

        AssertKey(InputEventType.KeyDown, Key.Space);
        AssertKey(InputEventType.KeyRepeat, Key.Space);
        AssertKey(InputEventType.KeyUp, Key.Space);
        AssertMove(new Vector2(30, 40), new Vector2(3, 4));
        AssertMouseButton(InputEventType.MouseButtonDown, MouseButton.Right);
        Assert.True(Input.PollEvent(out var release));
        Assert.Equal(InputEventType.MouseButtonUp, release.Type);
        Assert.Equal(new Vector2(30, 40), release.MousePosition);
        Assert.True(Input.PollEvent(out var wheel));
        Assert.Equal(InputEventType.MouseWheel, wheel.Type);
        Assert.Equal(new Vector2(0, 2), wheel.MouseWheel);
        Assert.False(Input.PollEvent(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenPushedAndRealEventsAreMixed_ThenTheyFollowTheSameRules()
    {
        Push(InputEventType.KeyUp, Key.A);
        Push(InputEventType.KeyRepeat, Key.A);
        Input.SetKey(Key.A, true);
        Push(InputEventType.KeyDown, Key.A);
        Push(InputEventType.KeyUp, Key.A);
        Push(InputEventType.KeyDown, Key.B);
        Input.ReleaseAll();
        Input.BeginFrame();

        AssertKey(InputEventType.KeyDown, Key.A);
        AssertKey(InputEventType.KeyUp, Key.A);
        AssertKey(InputEventType.KeyDown, Key.B);
        AssertKey(InputEventType.KeyUp, Key.B);
        Assert.False(Input.PollEvent(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenCharactersAreTypedOrPushed_ThenEachComesAsOneEvent()
    {
        Input.TypeCharacter(0xE9);
        var pushed = new InputEvent
        {
            Type = InputEventType.Text,
            Character = 0x1F642
        };
        Input.PushEvent(pushed);
        Input.BeginFrame();

        Assert.True(Input.PollEvent(out var typed));
        Assert.True(Input.PollEvent(out var pushedAgain));

        Assert.Equal(InputEventType.Text, typed.Type);
        Assert.Equal(0xE9, typed.Character);
        Assert.Equal(0x1F642, pushedAgain.Character);
        Assert.False(Input.PollEvent(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenTextIsTyped_ThenItComesOneCharacterAtATimeWithoutWhatCannotBeTyped()
    {
        Input.TypeText("a\t\ré🙂"u8, false);
        Input.BeginFrame();

        Assert.True(Input.PollEvent(out var first));
        Assert.True(Input.PollEvent(out var second));
        Assert.True(Input.PollEvent(out var third));

        Assert.Equal('a', first.Character);
        Assert.Equal(0xE9, second.Character);
        Assert.Equal(0x1F642, third.Character);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void WhenTextWithALineBreakIsPasted_ThenTheBreakComesOnce()
    {
        Input.TypeText("a\r\nb"u8, false);
        Input.BeginFrame();

        Assert.True(Input.PollEvent(out var first));
        Assert.True(Input.PollEvent(out var second));
        Assert.True(Input.PollEvent(out var third));

        Assert.Equal('a', first.Character);
        Assert.Equal('\n', second.Character);
        Assert.Equal('b', third.Character);
        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void WhenTextReplacesACharacter_ThenItComesAfterABackspace()
    {
        Input.TypeText("é"u8, true);
        Input.BeginFrame();

        Assert.True(Input.PollEvent(out var pressed));
        Assert.True(Input.PollEvent(out var released));
        Assert.True(Input.PollEvent(out var typed));

        Assert.Equal(InputEventType.KeyDown, pressed.Type);
        Assert.Equal(Key.Backspace, pressed.Key);
        Assert.Equal(InputEventType.KeyUp, released.Type);
        Assert.Equal(Key.Backspace, released.Key);
        Assert.Equal(0xE9, typed.Character);
        Assert.False(Input.PollEvent(out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0x0D)]
    [InlineData(0x7F)]
    [InlineData(0x85)]
    [InlineData(0xD800)]
    [InlineData(0x110000)]
    public void WhenACharacterThatIsNotTypedIsPushed_ThenItIsAProblem(int character)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character
        };

        Input.PushEvent(inputEvent);
        Input.BeginFrame();

        Assert.False(Input.PollEvent(out _));
        Assert.Contains("a Character that's typed", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenATextCommandIsPushedOrGiven_ThenItComesAsAnEvent()
    {
        var pushed = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = InputTextCommand.Cut
        };
        Input.PushEvent(pushed);
        Input.CommandText(InputTextCommand.SelectAll);
        Input.BeginFrame();

        Assert.True(Input.PollEvent(out var cut));
        Assert.True(Input.PollEvent(out var selectAll));

        Assert.Equal(InputEventType.TextCommand, cut.Type);
        Assert.Equal(InputTextCommand.Cut, cut.TextCommand);
        Assert.Equal(InputTextCommand.SelectAll, selectAll.TextCommand);
        Assert.False(Input.PollEvent(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(InputTextCommand.None)]
    [InlineData((InputTextCommand)4)]
    public void WhenATextCommandIsPushedWithoutItsCommand_ThenItIsAProblem(InputTextCommand command)
    {
        var inputEvent = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = command
        };

        Input.PushEvent(inputEvent);
        Input.BeginFrame();

        Assert.False(Input.PollEvent(out _));
        Assert.Contains("without its TextCommand", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAnIncompleteEventIsPushed_ThenItIsAProblem()
    {
        Input.PushEvent(default);
        Push(InputEventType.KeyDown, Key.None);
        Push(InputEventType.KeyDown, (Key)200);
        Push(InputEventType.MouseButtonUp, MouseButton.None);
        Push(InputEventType.MouseButtonDown, (MouseButton)(-1));
        Input.BeginFrame();

        Assert.False(Input.PollEvent(out _));
        Assert.Equal(5, LogMessages.Messages.Count);
    }

    [Fact]
    public void WhenTextIsAlwaysWanted_ThenItIsWantedUntilTheInputIsShutDown()
    {
        var isWantedAtFirst = Input.IsTextWanted;

        Input.IsTextAlwaysWanted = true;
        Input.IsTextWanted = false;
        var isWanted = Input.IsTextWanted;
        Input.Shutdown();

        Assert.Equal((false, true, false), (isWantedAtFirst, isWanted, Input.IsTextWanted));
    }

    [Fact]
    public void WhenTheInputIsInitialized_ThenItKeepsItsEventsInDnaMemory()
    {
        Input.Shutdown();
        var liveCount = Memory.Allocator.LiveCount;

        Assert.False(Input.Initialize().IsError);
        var keptCount = Memory.Allocator.LiveCount;
        Input.Shutdown();

        Assert.True(keptCount > liveCount);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
        Assert.False(Input.Initialize().IsError);
    }

    [Fact]
    public void GivenAnEventThatWasNotPolled_WhenTheInputIsInitializedAgain_ThenItIsForgotten()
    {
        Input.SetKey(Key.Space, true);
        Input.BeginFrame();
        Input.Shutdown();

        Assert.False(Input.Initialize().IsError);

        Assert.False(Input.PollEvent(out _));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoMemory_WhenTheInputIsInitialized_ThenItIsAnError()
    {
        Input.Shutdown();
        Memory.Shutdown();

        var result = Input.Initialize();

        TestMemory.InitializeShared();
        Assert.Equal(ErrorCode.NotInitialized, result.Error.Code);
        Assert.False(Input.IsInitialized);
        Assert.False(Input.Initialize().IsError);
    }

    [Fact]
    public void GivenNoInput_WhenAnEventComes_ThenItIsAProblem()
    {
        Input.Shutdown();

        Input.SetKey(Key.A, true);
        Input.BeginFrame();

        Assert.False(Input.PollEvent(out _));
        Assert.Contains("before the input was initialized", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(Input.Initialize().IsError);
    }

    [Fact]
    public void GivenAnEventThatWasNotPolled_WhenTheNextFrameBegins_ThenOnlyTheEventAfterItIsNew()
    {
        Input.SetKey(Key.A, true);
        Input.BeginFrame();
        Input.SetKey(Key.B, true);

        Input.BeginFrame();

        Assert.Equal(1, Input.NewEventCount);
        Assert.Equal(Key.B, Input.GetNewEvent(0).Key);
    }

    [Fact]
    public void GivenANewEvent_WhenItIsPolled_ThenItIsNotNewAnymore()
    {
        Input.SetKey(Key.A, true);
        Input.SetKey(Key.B, true);
        Input.BeginFrame();

        _ = Input.PollEvent(out _);

        Assert.Equal(1, Input.NewEventCount);
        Assert.Equal(Key.B, Input.GetNewEvent(0).Key);
    }

    [Fact]
    public void WhenEveryKeyIsPressed_ThenEachIsItsOwn()
    {
        var keys = Enum.GetValues<Key>();
        foreach (var key in keys)
        {
            Input.SetKey(key, true);
        }

        Input.BeginFrame();

        Assert.Equal(Key.None, keys[0]);
        for (var i = 1; i < keys.Length; i++)
        {
            AssertKey(InputEventType.KeyDown, keys[i]);
        }

        Assert.False(Input.PollEvent(out _));
    }

    [Fact]
    public void GivenAFullQueue_WhenAHeldKeyAndButtonAreReleased_ThenTheirReleasesAreNotLost()
    {
        Input.SetKey(Key.W, true);
        Input.SetMouseButton(MouseButton.Left, true);
        for (var i = 0; i < InputQueue.Capacity; i++)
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

        Assert.Equal(InputQueue.Capacity, count);
        Assert.Equal(InputEventType.KeyUp, beforeLast.Type);
        Assert.Equal(Key.W, beforeLast.Key);
        Assert.Equal(InputEventType.MouseButtonUp, last.Type);
    }

    [Fact]
    public void GivenAKeyWhosePressWasLost_WhenItIsPressedLater_ThenItWorksAgain()
    {
        for (var i = 0; i < InputQueue.Capacity; i++)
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
    public void WhenTheQueueGoesRoundItsArray_ThenEventsStayInOrder()
    {
        const int eventsPerFrame = (InputQueue.Capacity / 2) + 100;
        var isDown = false;
        for (var frame = 0; frame < 3; frame++)
        {
            for (var i = 0; i < eventsPerFrame; i++)
            {
                isDown = !isDown;
                Input.SetKey(Key.A, isDown);
            }

            Input.BeginFrame();
            var count = 0;
            var expectsDown = true;
            while (Input.PollEvent(out var inputEvent))
            {
                Assert.Equal(expectsDown ? InputEventType.KeyDown : InputEventType.KeyUp, inputEvent.Type);
                expectsDown = !expectsDown;
                count++;
            }

            Assert.Equal(eventsPerFrame, count);
        }

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenInputComesAndIsPolled_ThenNoGarbageIsMade()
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

    private static void Push(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        Input.PushEvent(inputEvent);
    }

    private static void Push(InputEventType type, MouseButton button)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            MouseButton = button
        };
        Input.PushEvent(inputEvent);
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
