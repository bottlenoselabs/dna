// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static partial class Animation
{
    public static void AddSystems(
        World world,
        in AnimationClips clips,
        float stepSeconds)
    {
        world.Set(clips);
        world.Set(default(AnimationEditing));
        world.AddSystem(new AnimationPosing(world, stepSeconds), SystemPhase.PostUpdate);
    }

    public static void PoseAt(
        World world,
        AnimationClip clip,
        float seconds)
    {
        ref readonly var clips = ref world.Get<AnimationClips>();
        if (!clips.Has(clip))
        {
            return;
        }

        var clipSeconds = Math.Clamp(seconds, 0, clips.GetDurationSeconds(clip));
        foreach (var table in world.Query<AnimationPlaying>())
        {
            var playing = table.GetSpan<AnimationPlaying>();
            for (var row = 0; row < playing.Length; row++)
            {
                if (playing[row].Clip == clip)
                {
                    playing[row].Seconds = clipSeconds;
                }
            }
        }

        AnimationPosing.PoseParts(clips, world.Query<AnimationPart, Transform>().With<ChildOf>());
        if (world.Has<WorldTransformRun>())
        {
            new WorldTransformUpdating(world).Run(world);
        }
    }
}
