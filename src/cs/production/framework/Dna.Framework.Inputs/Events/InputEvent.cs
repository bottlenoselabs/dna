// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct InputEvent
{
    public InputEventType Type { get; init; }

    public Key Key { get; init; }

    public MouseButton MouseButton { get; init; }

    public Vector2 MousePosition { get; init; }

    public Vector2 MouseMovement { get; init; }

    public Vector2 MouseWheel { get; init; }

    public int Character { get; init; }

    public InputTextCommand TextCommand { get; init; }

    public int Gamepad { get; init; }

    public GamepadButton GamepadButton { get; init; }

    public GamepadStick GamepadStick { get; init; }

    public Vector2 StickPosition { get; init; }
}
