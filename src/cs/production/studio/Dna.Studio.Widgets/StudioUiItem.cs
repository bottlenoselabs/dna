// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

internal struct StudioUiItem
{
    public UiRectangle Rectangle;
    public uint Id;
    public bool IsPlaced;
    public bool IsFocused;
    public bool HasTooltip;
    public bool HasBadge;
    public float BadgeLeft;
}
