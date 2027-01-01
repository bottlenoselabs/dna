// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct BrowserGamepad
{
    public int IsConnected;
    public BrowserGamepadButtons Buttons;
    public float LeftStickRight;
    public float LeftStickDown;
    public float RightStickRight;
    public float RightStickDown;
    public float LeftTrigger;
    public float RightTrigger;
}
