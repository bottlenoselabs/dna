// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static class Animation
{
    public static void AddSystems(
        World world,
        in AnimationClips clips,
        float stepSeconds)
    {
        world.Set(clips);
        world.AddSystem(new AnimationPosing(world, stepSeconds), SystemPhase.PostUpdate);
    }
}
