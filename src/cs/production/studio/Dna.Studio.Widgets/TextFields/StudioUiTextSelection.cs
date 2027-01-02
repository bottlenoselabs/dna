// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

internal struct StudioUiTextSelection
{
    public int Cursor;
    public int Anchor;

    public readonly int Start => Math.Min(Cursor, Anchor);

    public readonly int End => Math.Max(Cursor, Anchor);

    public readonly bool IsEmpty => Cursor == Anchor;
}
