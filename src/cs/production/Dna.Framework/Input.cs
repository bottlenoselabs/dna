// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Input
{
    private static MemoryLock _lock;
    private static InputQueue _queue;
    private static InputState _next;
    private static InputState _frame;

    public static Vector2 MousePosition => _frame.MousePosition;

    public static bool PollEvent(out InputEvent inputEvent)
    {
        _lock.Enter();
        var isTaken = _queue.TryTake(out inputEvent);
        _lock.Exit();
        return isTaken;
    }

    public static bool IsDown(Key key)
    {
        return _frame.Keys.IsDown((int)key);
    }

    public static bool IsDown(MouseButton button)
    {
        return _frame.MouseButtons.IsDown((int)button);
    }

    internal static void BeginFrame()
    {
        _lock.Enter();
        var lostCount = _queue.LostCount;
        _queue.BeginFrame();
        _frame = _next;
        _lock.Exit();
        if (lostCount > 0)
        {
            Log.Write(LogLevel.Warning, "A frame took too long, so input events were lost: {0}"u8, lostCount);
        }
    }

    internal static void Reset()
    {
        _lock.Enter();
        _queue = default;
        _next = default;
        _frame = default;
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
        if (_next.Keys.IsDown((int)key))
        {
            _queue.Add(new InputEvent { Type = InputEventType.KeyRepeat, Key = key, MousePosition = _next.MousePosition });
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
        _next.MousePosition = position;
        _lock.Exit();
    }

    internal static void MoveMouse(Vector2 position, Vector2 movement)
    {
        _lock.Enter();
        _next.MousePosition = position;
        _queue.Add(new InputEvent { Type = InputEventType.MouseMove, MousePosition = position, MouseMovement = movement });
        _lock.Exit();
    }

    internal static void TurnMouseWheel(Vector2 wheel)
    {
        _lock.Enter();
        _queue.Add(new InputEvent { Type = InputEventType.MouseWheel, MousePosition = _next.MousePosition, MouseWheel = wheel });
        _lock.Exit();
    }

    internal static void ReleaseMouseButtons()
    {
        _lock.Enter();
        ReleaseEveryMouseButton();
        _lock.Exit();
    }

    internal static void ReleaseAll()
    {
        _lock.Enter();
        for (var i = 0; i < InputButtons.Count; i++)
        {
            ChangeKey((Key)i, false);
        }

        ReleaseEveryMouseButton();
        _lock.Exit();
    }

    private static void ReleaseEveryMouseButton()
    {
        for (var i = 0; i < InputButtons.Count; i++)
        {
            ChangeMouseButton((MouseButton)i, false);
        }
    }

    private static void ChangeKey(Key key, bool isDown)
    {
        if (_next.Keys.TrySet((int)key, isDown))
        {
            var type = isDown ? InputEventType.KeyDown : InputEventType.KeyUp;
            _queue.Add(new InputEvent { Type = type, Key = key, MousePosition = _next.MousePosition });
        }
    }

    private static void ChangeMouseButton(MouseButton button, bool isDown)
    {
        if (_next.MouseButtons.TrySet((int)button, isDown))
        {
            var type = isDown ? InputEventType.MouseButtonDown : InputEventType.MouseButtonUp;
            _queue.Add(new InputEvent { Type = type, MouseButton = button, MousePosition = _next.MousePosition });
        }
    }
}
