// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiGamepadKeys
{
    public UiStick LeftStick;
    public UiStick RightStick;
    public Key RepeatedKey;
    public TimeSpan RepeatTime;
}
