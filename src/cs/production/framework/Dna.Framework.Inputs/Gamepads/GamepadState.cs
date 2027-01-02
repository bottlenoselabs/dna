// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GamepadState
{
    public InputButtons Buttons;
    public Vector2 LeftStick;
    public Vector2 RightStick;

    public readonly int HeldCount => Buttons.HeldCount + CountMoved(LeftStick) + CountMoved(RightStick);

    private static int CountMoved(Vector2 stickPosition)
    {
        return stickPosition == Vector2.Zero ? 0 : 1;
    }
}
