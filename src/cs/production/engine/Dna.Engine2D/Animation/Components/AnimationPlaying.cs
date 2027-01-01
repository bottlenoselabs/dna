// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[UsesOnlyArguments]
public struct AnimationPlaying
{
    public AnimationClip Clip;
    public float Seconds;
    public float Speed;
    public float BlendSeconds;

    public static AnimationPlaying Create(AnimationClip clip, float blendSeconds = 0)
    {
        return new AnimationPlaying
        {
            Clip = clip,
            Speed = 1,
            BlendSeconds = blendSeconds
        };
    }
}
