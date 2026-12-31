// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeOptions
{
    public ColorSrgb Color { get; init; }

    public ColorSrgb BorderColor { get; init; }

    public float BorderWidth { get; init; }

    public ShapeWidthUnit WidthUnit { get; init; }
}
