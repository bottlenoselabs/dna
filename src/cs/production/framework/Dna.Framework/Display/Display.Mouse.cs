// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private const float PointsFromEdge = 12;

    private static bool _wasMouseToKeep;

    private static bool IsMouseToKeep => App.IsMouseKeptInWindow && !App.IsReplaying;

    private static bool IsMouseToChange => Volatile.Read(ref _wasMouseToKeep) != IsMouseToKeep;

    internal static Vector2 KeepInside(Vector2 position, Vector2 size)
    {
        var closest = Vector2.Min(new Vector2(PointsFromEdge), size / 2);
        return Vector2.Clamp(position, closest, size - closest);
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
