// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Input
{
    private static MemoryLock _lock;
    private static InputQueue _queue;
    private static InputState _state;
    private static bool _isReplaying;
    private static bool _isTextWanted;
    private static bool _isTextAlwaysWanted;

    public static void PushEvent(in InputEvent inputEvent)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown or InputEventType.KeyRepeat or InputEventType.KeyUp when inputEvent.Key is <= Key.None or > Key.Menu:
                Checks.Fail("An input event for a key was pushed without its Key."u8);
                break;
            case InputEventType.MouseButtonDown or InputEventType.MouseButtonUp when inputEvent.MouseButton is <= MouseButton.None or > MouseButton.Forward:
                Checks.Fail("An input event for a mouse button was pushed without its MouseButton."u8);
                break;
            case InputEventType.KeyDown:
                SetKey(inputEvent.Key, true);
                break;
            case InputEventType.KeyRepeat:
                RepeatKey(inputEvent.Key);
                break;
            case InputEventType.KeyUp:
                SetKey(inputEvent.Key, false);
                break;
            case InputEventType.MouseButtonDown:
                SetMouseButton(inputEvent.MouseButton, true);
                break;
            case InputEventType.MouseButtonUp:
                SetMouseButton(inputEvent.MouseButton, false);
                break;
            case InputEventType.MouseMove:
                MoveMouse(inputEvent.MousePosition, inputEvent.MouseMovement);
                break;
            case InputEventType.MouseWheel:
                TurnMouseWheel(inputEvent.MouseWheel);
                break;
            case InputEventType.Text when !IsTypedCharacter(inputEvent.Character):
                Checks.Fail("An input event for text was pushed without a Character that's typed, such as a letter."u8);
                break;
            case InputEventType.Text:
                TypeCharacter(inputEvent.Character);
                break;
            case InputEventType.TextCommand when inputEvent.TextCommand is <= InputTextCommand.None or > InputTextCommand.Cut:
                Checks.Fail("An input event for a text command was pushed without its TextCommand."u8);
                break;
            case InputEventType.TextCommand:
                CommandText(inputEvent.TextCommand);
                break;
            case InputEventType.GamepadButtonDown or InputEventType.GamepadButtonUp or InputEventType.GamepadStickMove or InputEventType.GamepadRemoved or InputEventType.GamepadAdded:
                PushGamepadEvent(inputEvent);
                break;
            default:
                Checks.Fail("An input event was pushed without its Type."u8);
                break;
        }
    }

    internal static ArrayFrozen<InputEvent> TakeEvents(MemoryStack stack)
    {
        _lock.Enter();
        var events = _queue.TakeAll(stack, out var lostCount);
        _lock.Exit();
        if (lostCount > 0)
        {
            Log.Warning("{0} input events were lost, because at most {1} can come for one frame."u8, lostCount, InputQueue.Capacity);
        }

        return events;
    }

    internal static void BeginReplay()
    {
        _lock.Enter();
        _isReplaying = true;
        _lock.Exit();
    }

    internal static void Replay(in InputEvent inputEvent)
    {
        _lock.Enter();
        _ = _queue.TryAdd(inputEvent, 0);
        _lock.Exit();
    }

    public static bool IsInitialized => _queue.IsAlive;

    public static bool IsTextAlwaysWanted
    {
        get => Volatile.Read(ref _isTextAlwaysWanted);
        set => Volatile.Write(ref _isTextAlwaysWanted, value);
    }

    internal static bool IsTextWanted
    {
        get => IsTextAlwaysWanted || Volatile.Read(ref _isTextWanted);
        set => Volatile.Write(ref _isTextWanted, value);
    }

    public static Result Initialize()
    {
        if (IsInitialized)
        {
            Checks.Fail("The input is already initialized: shut it down before initializing it again."u8);
            return Result.Success;
        }

        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the input."u8);
        }

        _lock.Enter();
        _gamepads = ArrayFrozen.Create<GamepadState>(Memory.Allocator, MostGamepads);
        _keyCharacters = ArrayFrozen.Create<char>(Memory.Allocator, KeyCharacters.Count);
        var isCreated = _gamepads.IsAlive && _keyCharacters.IsAlive && _queue.Create(Memory.Allocator);
        _lock.Exit();
        return isCreated ? Result.Success : new Error(ErrorCode.OutOfMemory, "There's no memory left for input events."u8);
    }

    public static void Shutdown()
    {
        _lock.Enter();
        _queue.Destroy();
        _gamepads.Destroy();
        _gamepads = default;
        _keyCharacters.Destroy();
        _keyCharacters = default;
        _wasFocused = false;
        _state = default;
        _isReplaying = false;
        _isTextWanted = false;
        _isTextAlwaysWanted = false;
        _lock.Exit();
    }

    internal static void SetKey(Key key, bool isDown)
    {
        _lock.Enter();
        ChangeKey(key, isDown);
        _lock.Exit();
    }

    internal static void RepeatKey(Key key)
    {
        _lock.Enter();
        if (_state.Keys.IsHeld((int)key))
        {
            var inputEvent = new InputEvent
            {
                Type = InputEventType.KeyRepeat,
                Key = key,
                MousePosition = _state.MousePosition
            };
            AddEvent(inputEvent);
        }

        _lock.Exit();
    }

    internal static void SetMouseButton(MouseButton button, bool isDown)
    {
        _lock.Enter();
        ChangeMouseButton(button, isDown);
        _lock.Exit();
    }

    internal static void SetMousePosition(Vector2 position)
    {
        _lock.Enter();
        _state.MousePosition = position;
        _lock.Exit();
    }

    internal static void MoveMouse(Vector2 position, Vector2 movement)
    {
        _lock.Enter();
        _state.MousePosition = position;
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = position,
            MouseMovement = movement
        };
        AddEvent(inputEvent);
        _lock.Exit();
    }

    internal static void TurnMouseWheel(Vector2 wheel)
    {
        _lock.Enter();
        var inputEvent = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MousePosition = _state.MousePosition,
            MouseWheel = wheel
        };
        AddEvent(inputEvent);
        _lock.Exit();
    }

    internal static void TypeCharacter(int character)
    {
        _lock.Enter();
        var inputEvent = new InputEvent
        {
            Type = InputEventType.Text,
            Character = character,
            MousePosition = _state.MousePosition
        };
        AddEvent(inputEvent);
        _lock.Exit();
    }

    internal static void CommandText(InputTextCommand command)
    {
        _lock.Enter();
        var inputEvent = new InputEvent
        {
            Type = InputEventType.TextCommand,
            TextCommand = command,
            MousePosition = _state.MousePosition
        };
        AddEvent(inputEvent);
        _lock.Exit();
    }

    internal static void TypeText(ReadOnlySpan<byte> utf8, bool isReplacingCharacter)
    {
        if (isReplacingCharacter)
        {
            SetKey(Key.Backspace, true);
            SetKey(Key.Backspace, false);
        }

        var index = 0;
        while (index < utf8.Length)
        {
            var character = Utf8.ReadCodePoint(utf8[index..], out var consumed);
            index += consumed;
            if (IsTypedCharacter(character))
            {
                TypeCharacter(character);
            }
        }
    }

    internal static bool IsTypedCharacter(int character)
    {
        var isControl = character is (< 0x20 and not '\n') or (>= 0x7F and <= 0x9F);
        var isSurrogate = character is >= 0xD800 and <= 0xDFFF;
        return !isControl && !isSurrogate && character <= 0x10FFFF;
    }

    internal static void ReleaseMouseButtons()
    {
        _lock.Enter();
        ReleaseEveryMouseButton();
        _lock.Exit();
    }

    internal static void ReleaseKeysAndMouseButtons()
    {
        _lock.Enter();
        ReleaseEveryKey();
        ReleaseEveryMouseButton();
        _lock.Exit();
    }

    internal static void ReleaseAll()
    {
        _lock.Enter();
        ReleaseEveryKey();
        ReleaseEveryMouseButton();
        ReleaseEveryGamepad();
        _lock.Exit();
    }

    private static void ReleaseEveryKey()
    {
        for (var i = 0; i < InputButtons.Count; i++)
        {
            ChangeKey((Key)i, false);
        }
    }

    private static void ReleaseEveryMouseButton()
    {
        for (var i = 0; i < InputButtons.Count; i++)
        {
            ChangeMouseButton((MouseButton)i, false);
        }
    }

    private static void AddEvent(in InputEvent inputEvent)
    {
        _ = TryAddEvent(inputEvent, CountHeld());
    }

    private static bool TryAddEvent(in InputEvent inputEvent, int reservedCount)
    {
        return !_isReplaying && _queue.TryAdd(inputEvent, reservedCount);
    }

    private static void ChangeKey(Key key, bool isDown)
    {
        if (key != Key.None && _state.Keys.IsHeld((int)key) != isDown)
        {
            var inputEvent = new InputEvent
            {
                Type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp,
                Key = key,
                MousePosition = _state.MousePosition
            };
            Change(
                ref _state.Keys,
                (int)key,
                isDown,
                inputEvent);
        }
    }

    private static void ChangeMouseButton(MouseButton button, bool isDown)
    {
        if (button != MouseButton.None && _state.MouseButtons.IsHeld((int)button) != isDown)
        {
            var inputEvent = new InputEvent
            {
                Type = isDown ? InputEventType.MouseButtonDown : InputEventType.MouseButtonUp,
                MouseButton = button,
                MousePosition = _state.MousePosition
            };
            Change(
                ref _state.MouseButtons,
                (int)button,
                isDown,
                inputEvent);
        }
    }

    private static void Change(
        ref InputButtons buttons,
        int index,
        bool isDown,
        in InputEvent inputEvent)
    {
        if (!isDown)
        {
            buttons.Release(index);
            AddEvent(inputEvent);
            return;
        }

        var releaseCount = CountHeld() + 1;
        if (TryAddEvent(inputEvent, releaseCount))
        {
            buttons.Hold(index);
        }
    }
}
