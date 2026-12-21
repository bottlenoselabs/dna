// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct AnimationPlaying2D
{
    public AnimationClip2D Clip;
    public float Seconds;
    public float Speed;

    public static AnimationPlaying2D Create(AnimationClip2D clip)
    {
        return new AnimationPlaying2D
        {
            Clip = clip,
            Speed = 1
        };
    }
}
