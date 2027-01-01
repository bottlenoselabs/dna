// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal struct GamepadInput
{
    public GamepadButtonLights Buttons;

    public bool IsConnected { get; set; }

    public Vector2 LeftStickPosition { get; private set; }

    public Vector2 RightStickPosition { get; private set; }

    public void MoveStick(GamepadStick stick, Vector2 position)
    {
        if (stick == GamepadStick.Left)
        {
            LeftStickPosition = position;
        }
        else
        {
            RightStickPosition = position;
        }
    }
}
