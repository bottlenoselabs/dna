// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GamepadFunctions
{
    public const float DeadZone = 0.24f;

    private const float TriggerPressedAt = 0.3f;
    private const float TriggerReleasedAt = 0.2f;
    private const float LongestStickSquared = 1.0001f;

    public static Vector2 GetStickPosition(Vector2 measuredPosition)
    {
        var length = measuredPosition.Length();
        if (!(length > DeadZone))
        {
            return Vector2.Zero;
        }

        var direction = measuredPosition / length;
        var shareOutsideDeadZone = (length - DeadZone) / (1 - DeadZone);
        return direction * Math.Min(shareOutsideDeadZone, 1);
    }

    public static bool IsStickPosition(Vector2 position)
    {
        return position.LengthSquared() <= LongestStickSquared;
    }

    public static bool IsTriggerDown(float pressedShare, bool wasDown)
    {
        return pressedShare > (wasDown ? TriggerReleasedAt : TriggerPressedAt);
    }
}
