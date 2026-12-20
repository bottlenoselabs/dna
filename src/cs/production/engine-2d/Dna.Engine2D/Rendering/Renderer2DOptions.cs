// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public readonly struct Renderer2DOptions
{
    public int MaximumSpriteCount { get; init; }

    public GpuFilter Filter { get; init; }
}
