// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public readonly ref struct EditorUiNumberScrubberOptions
{
    public float Step { get; init; }

    public int Precision { get; init; }

    public float Minimum { get; init; }

    public float Maximum { get; init; }

    public ReadOnlySpan<byte> Unit { get; init; }
}
