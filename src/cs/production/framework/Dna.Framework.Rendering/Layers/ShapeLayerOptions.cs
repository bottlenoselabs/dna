// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapeLayerOptions
{
    public ShapeClip Clip { get; init; }

    public float BlurPixels { get; init; }

    public bool IsAdded { get; init; }
}
