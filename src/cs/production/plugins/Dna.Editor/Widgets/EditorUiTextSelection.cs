// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal struct EditorUiTextSelection
{
    public int Cursor;
    public int Anchor;

    public readonly int Start => Math.Min(Cursor, Anchor);

    public readonly int End => Math.Max(Cursor, Anchor);

    public readonly bool IsEmpty => Cursor == Anchor;
}
