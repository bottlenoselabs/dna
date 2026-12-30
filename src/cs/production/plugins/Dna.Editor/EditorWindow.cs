// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

internal struct EditorWindow
{
    public StringBounded Title;
    public Vector2 Position;
    public StudioUiDock Dock;
    public bool IsOpen;
    public bool IsBegun;
    public bool IsListed;
    public bool IsUsed;
}
