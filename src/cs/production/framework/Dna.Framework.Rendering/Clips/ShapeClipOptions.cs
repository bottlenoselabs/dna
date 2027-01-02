// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeClipOptions
{
    public ShapeCorners CornerRadii { get; init; }

    public float Rotation { get; init; }

    public float EdgePixels { get; init; }

    public ShapeClip Inside { get; init; }

    public bool IsInverted { get; init; }
}
