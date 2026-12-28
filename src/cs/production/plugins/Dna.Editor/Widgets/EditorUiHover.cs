// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal struct EditorUiHover
{
    public uint Id;
    public long LastFrame;
    public TimeSpan Since;
    public bool IsPressed;
}
