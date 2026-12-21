// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct AnimationPlaying
{
    public AnimationClip Clip;
    public float Seconds;
    public float Speed;

    public static AnimationPlaying Create(AnimationClip clip)
    {
        return new AnimationPlaying
        {
            Clip = clip,
            Speed = 1
        };
    }
}
