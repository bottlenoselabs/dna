// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private const float PointsFromEdge = 12;

    private static MemoryLock _mouseAreaLock;
    private static DisplayArea _mouseArea;
    private static bool _isMouseAreaChanged;
    private static bool _wasMouseToKeep;

    public static DisplayArea MouseArea
    {
        get
        {
            _mouseAreaLock.Enter();
            var area = _mouseArea;
            _mouseAreaLock.Exit();
            return area;
        }

        set
        {
            _mouseAreaLock.Enter();
            var isChanged = _mouseArea.Position != value.Position || _mouseArea.Size != value.Size;
            _mouseArea = value;
            _mouseAreaLock.Exit();
            if (isChanged)
            {
                Volatile.Write(ref _isMouseAreaChanged, true);
            }
        }
    }

    private static bool IsMouseToKeep => IsMouseKeptInWindow && !Settings.IsReplaying;

    private static bool IsMouseToChange => Volatile.Read(ref _wasMouseToKeep) != IsMouseToKeep || Volatile.Read(ref _isMouseAreaChanged);

    internal static Vector2 KeepInside(
        Vector2 position,
        Vector2 size,
        DisplayArea area)
    {
        var closest = Vector2.Min(new Vector2(PointsFromEdge), size / 2);
        var topLeft = closest;
        var bottomRight = size - closest;
        if (area.Size != Vector2.Zero)
        {
            topLeft = Vector2.Clamp(area.Position, topLeft, bottomRight);
            bottomRight = Vector2.Clamp(area.Position + area.Size, topLeft, bottomRight);
        }

        return Vector2.Clamp(position, topLeft, bottomRight);
    }

    internal static Vector2 GetMouseMovement(
        Vector2 pointerMovement,
        Vector2 lastPointer,
        Vector2 pointer)
    {
        var movementByDna = pointer - lastPointer;
        return pointerMovement - movementByDna;
    }

    private static void KeepMouse()
    {
        var isToKeep = IsMouseToKeep;
        Volatile.Write(ref _isMouseAreaChanged, false);
        Volatile.Write(ref _wasMouseToKeep, isToKeep);
        foreach (var entry in Windows)
        {
            if (TargetPlatform.IsWindows)
            {
                WindowsMouse.Update(entry.Value, isToKeep);
            }
            else if (TargetPlatform.IsMacOS)
            {
                AppleMouse.Update(entry.Value, isToKeep);
            }
        }
    }
}
