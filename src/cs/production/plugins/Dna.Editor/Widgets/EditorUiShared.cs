// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal partial struct EditorUiShared : IPluginState
{
    public MemoryBlock State;
    public ulong StateLayoutHash;
    public StringBounded Text;
    public StringBounded NumberText;
    public StringBounded ShownText;
    public StringBounded AutocompleteText;
    public StringBounded TableLabels;
}
