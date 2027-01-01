// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapePathPoint
{
    public Vector2 Position { get; init; }

    public float Width { get; init; }

    public ShapeJoin Join { get; init; }
}
