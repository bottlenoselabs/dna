// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct InputState
{
    public InputButtons Keys;
    public InputButtons MouseButtons;
    public Vector2 MousePosition;
    public Vector2 MouseMovement;
    public Vector2 MouseWheel;

    public void BeginFrame()
    {
        Keys.BeginFrame();
        MouseButtons.BeginFrame();
        MouseMovement = default;
        MouseWheel = default;
    }
}
