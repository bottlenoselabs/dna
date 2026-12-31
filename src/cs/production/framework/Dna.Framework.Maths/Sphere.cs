// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Sphere(Vector3 center, float radius)
{
    public Vector3 Center { get; } = center;

    public float Radius { get; } = radius;
}
