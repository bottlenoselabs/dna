// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public readonly ref struct EditorUiMenuItemOptions
{
    public bool IsDisabled { get; init; }

    public bool IsCheckable { get; init; }

    public bool IsChecked { get; init; }

    public ReadOnlySpan<byte> Shortcut { get; init; }
}
