// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct AnimationKey2D
{
    public int Track;
    public float Seconds;
    public float Angle;
    public Vector2 Offset;

    public static AnimationKey2D Create(
        int track,
        float seconds,
        float angle,
        Vector2 offset)
    {
        return new AnimationKey2D
        {
            Track = track,
            Seconds = seconds,
            Angle = angle,
            Offset = offset
        };
    }
}
