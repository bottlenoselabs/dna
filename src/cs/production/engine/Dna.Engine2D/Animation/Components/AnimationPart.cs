// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct AnimationPart
{
    public int Track;
    public Vector2 Joint;
    public Vector2 Pivot;
    public float AddedAngle;
    internal float PosedAngle;
    internal Vector2 PosedOffset;
}
