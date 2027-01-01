// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

[Flags]
internal enum BrowserGamepadButtons
{
    None = 0,
    South = 1 << 0,
    East = 1 << 1,
    West = 1 << 2,
    North = 1 << 3,
    LeftShoulder = 1 << 4,
    RightShoulder = 1 << 5,
    View = 1 << 8,
    Menu = 1 << 9,
    LeftStick = 1 << 10,
    RightStick = 1 << 11,
    UpArrow = 1 << 12,
    DownArrow = 1 << 13,
    LeftArrow = 1 << 14,
    RightArrow = 1 << 15
}
