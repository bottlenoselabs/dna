// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[AllowCopy]
public struct CollisionHit
{
    public Vector2 Position;
    public Vector2 Normal;
    public Entity Entity;
    public Entity Point;
}
