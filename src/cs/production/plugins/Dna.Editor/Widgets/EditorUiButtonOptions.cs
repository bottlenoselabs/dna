// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public readonly struct EditorUiButtonOptions
{
    public EditorUiButtonKind Kind { get; init; }

    public UiIcon Icon { get; init; }

    public bool IsDisabled { get; init; }

    public bool IsTrailing { get; init; }
}
