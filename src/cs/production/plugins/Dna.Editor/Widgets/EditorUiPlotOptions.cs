// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

[PublicAPI]
public readonly ref struct EditorUiPlotOptions
{
    public EditorUiPlotKind Kind { get; init; }

    public float Minimum { get; init; }

    public float Maximum { get; init; }

    public Vector2 Size { get; init; }

    public int Offset { get; init; }

    public bool HasColumnPerValue { get; init; }

    public ReadOnlySpan<byte> Overlay { get; init; }

    public float Threshold { get; init; }

    public ReadOnlySpan<byte> ThresholdLabel { get; init; }
}
