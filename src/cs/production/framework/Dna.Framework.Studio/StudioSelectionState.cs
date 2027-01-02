// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct StudioSelectionState
{
    public World World;
    public Entity Entity;
    public Vector2 ClickPosition;
    public bool IsClicked;
    public bool IsShowAsked;
}
