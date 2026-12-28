// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal struct EditorUiItem
{
    public UiRectangle Rectangle;
    public uint Id;
    public bool IsPlaced;
    public bool IsFocused;
    public bool HasTooltip;
    public bool HasBadge;
    public float BadgeLeft;
}
