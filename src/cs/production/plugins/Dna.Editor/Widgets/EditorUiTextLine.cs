// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal struct EditorUiTextLine
{
    public int Row;
    public int Start;
    public int End;
    public int NextStart;

    public readonly bool HasNext => NextStart > 0;

    public readonly bool EndsInsideAWord => NextStart == End && HasNext;
}
