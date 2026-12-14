// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Input
{
    private static MemoryLock _lock;
    private static InputState _next;
    private static InputState _frame;

    public static Vector2 MousePosition => _frame.MousePosition;

    public static Vector2 MouseMovement => _frame.MouseMovement;

    public static Vector2 MouseWheel => _frame.MouseWheel;

    public static bool IsDown(Key key)
    {
        return _frame.Keys.IsDown((int)key);
    }

    public static bool IsDown(MouseButton button)
    {
        return _frame.MouseButtons.IsDown((int)button);
    }

    public static bool WasPressed(Key key)
    {
        return _frame.Keys.WasPressed((int)key);
    }

    public static bool WasPressed(MouseButton button)
    {
        return _frame.MouseButtons.WasPressed((int)button);
    }

    public static bool WasReleased(Key key)
    {
        return _frame.Keys.WasReleased((int)key);
    }

    public static bool WasReleased(MouseButton button)
    {
        return _frame.MouseButtons.WasReleased((int)button);
    }

    internal static void BeginFrame()
    {
        _lock.Enter();
        _frame = _next;
        _next.BeginFrame();
        _lock.Exit();
    }

    internal static void Reset()
    {
        _lock.Enter();
        _next = default;
        _frame = default;
        _lock.Exit();
    }

    internal static void SetKey(Key key, bool isDown)
    {
        _lock.Enter();
        _next.Keys.Set((int)key, isDown);
        _lock.Exit();
    }

    internal static void SetMouseButton(MouseButton button, bool isDown)
    {
        _lock.Enter();
        _next.MouseButtons.Set((int)button, isDown);
        _lock.Exit();
    }

    internal static void SetMousePosition(Vector2 position)
    {
        _lock.Enter();
        _next.MousePosition = position;
        _lock.Exit();
    }

    internal static void AddMouseMovement(Vector2 movement)
    {
        _lock.Enter();
        _next.MouseMovement += movement;
        _lock.Exit();
    }

    internal static void AddMouseWheel(Vector2 wheel)
    {
        _lock.Enter();
        _next.MouseWheel += wheel;
        _lock.Exit();
    }

    internal static void ReleaseMouseButtons()
    {
        _lock.Enter();
        _next.MouseButtons.ReleaseAll();
        _lock.Exit();
    }

    internal static void ReleaseAll()
    {
        _lock.Enter();
        _next.Keys.ReleaseAll();
        _next.MouseButtons.ReleaseAll();
        _lock.Exit();
    }
}
