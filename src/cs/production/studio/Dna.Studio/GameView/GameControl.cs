// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameControl
{
    public bool IsTaken;
    public bool IsReleaseDue;
    public bool IsTyping;
    public bool IsLeftShiftDown;
    public bool IsRightShiftDown;
    public DisplayArea Picture;
}
