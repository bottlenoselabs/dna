// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeDash
{
    public float Length { get; init; }

    public float GapLength { get; init; }

    public float Offset { get; init; }

    public ShapeCap Cap { get; init; }

    public ShapeDashFit Fit { get; init; }

    internal bool IsSolid => !(GapLength > 0) || !float.IsFinite(Length + GapLength);
}
