// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public readonly ref struct EditorUiTreeRowOptions
{
    public bool IsSelected { get; init; }

    public ReadOnlySpan<byte> Trailing { get; init; }
}
