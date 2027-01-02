// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeOptions
{
    public Color Color { get; init; }

    public Color BorderColor { get; init; }

    public ShapeGradient Gradient { get; init; }

    public ShapeGradient BorderGradient { get; init; }

    public float BorderWidth { get; init; }

    public ShapeWidthUnit WidthUnit { get; init; }

    public float EdgePixels { get; init; }

    public ShapeDash Dash { get; init; }

    public float Blur { get; init; }

    public ShapeClip Clip { get; init; }

    public float Rotation { get; init; }
}
