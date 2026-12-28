// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal partial struct EditorUiShared : IPluginState
{
    public MemoryBlock State;
    public ulong StateLayoutHash;
    public StringFixed Text;
    public StringFixed NumberText;
    public StringFixed ShownText;
    public StringFixed AutocompleteText;
    public StringFixed TableLabels;
}
