// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct UiPlotOptions
{
    public float Minimum { get; init; }

    public float Maximum { get; init; }

    public Vector2 Size { get; init; }

    public int Offset { get; init; }

    public bool HasColumnPerValue { get; init; }
}
