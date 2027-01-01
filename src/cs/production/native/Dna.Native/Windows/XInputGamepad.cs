// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct XInputGamepad
{
    public XInputButtons Buttons;
    public byte LeftTrigger;
    public byte RightTrigger;
    public short LeftStickX;
    public short LeftStickY;
    public short RightStickX;
    public short RightStickY;
}
