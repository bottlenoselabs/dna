// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[ArrayFixed<InputControl>(Count)]
internal partial struct InputActionControls
{
    public const int ActionCount = 16;
    public const int CountPerDevice = 2;
    public const int CountPerAction = 2 * CountPerDevice;
    public const int Count = ActionCount * CountPerAction;
}
