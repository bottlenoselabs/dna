// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ShapePathOptions
{
    public const float DefaultMiterLimit = 4;

    public ShapeJoin Join { get; init; }

    public float MiterLimit { get; init; }

    public ShapeCap StartCap { get; init; }

    public ShapeCap EndCap { get; init; }

    public bool IsClosed { get; init; }
}
