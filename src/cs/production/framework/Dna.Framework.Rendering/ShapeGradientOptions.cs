// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeGradientOptions
{
    public ShapeGradientKind Kind { get; init; }

    public ShapeGradientRepeat Repeat { get; init; }

    public Vector2 Start { get; init; }

    public Vector2 End { get; init; }

    public Color StartColor { get; init; }

    public Color EndColor { get; init; }

    public bool IsOnShape { get; init; }
}
