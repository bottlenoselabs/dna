// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeCorners
{
    public ShapeCorners(float size)
    {
        TopLeft = size;
        TopRight = size;
        BottomRight = size;
        BottomLeft = size;
    }

    public float TopLeft { get; init; }

    public float TopRight { get; init; }

    public float BottomRight { get; init; }

    public float BottomLeft { get; init; }

    internal Vector4 FromBottomLeft => new(BottomLeft, BottomRight, TopRight, TopLeft);
}
