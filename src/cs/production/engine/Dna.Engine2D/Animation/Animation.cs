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
        world.AddSystem(new SpriteAnimating(world, stepSeconds), SystemPhase.PostUpdate);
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
                    playing[row].BlendSeconds = 0;
                }
            }
        }

        PoseParts(world);
    }

    public static void ReloadClips(World world)
    {
        ref var clips = ref world.Get<AnimationClips>();
        if (!clips.TakeIsCooked())
        {
            return;
        }

        var isAnyReloaded = false;
        for (var number = 1; number <= clips.Count; number++)
        {
            var clip = new AnimationClip(number);
            if (clips.GetPath(clip).IsEmpty)
            {
                continue;
            }

            var reloaded = clips.Reload(clip);
            if (reloaded.IsError)
            {
                Log.Error("The animation clip '{0}' couldn't be read again, so it stays as it was: {1}"u8, clips.GetPath(clip), reloaded.Error);
            }
            else if (reloaded.Value)
            {
                Log.Info("The animation clip '{0}' was reloaded."u8, clips.GetPath(clip));
                isAnyReloaded = true;
            }
        }

        if (isAnyReloaded)
        {
            ref var editing = ref world.Get<AnimationEditing>();
            editing.Seconds = clips.Has(editing.Clip) ? Math.Min(editing.Seconds, clips.GetDurationSeconds(editing.Clip)) : 0;
            PoseParts(world);
        }
    }

    private static void PoseParts(World world)
    {
        ref readonly var clips = ref world.Get<AnimationClips>();
        AnimationPosing.PoseParts(
            clips,
            world.Query<AnimationPart, Transform>().With<ChildOf>(),
            0);
        if (world.Has<WorldTransformRun>())
        {
            new WorldTransformUpdating(world).Run(world);
        }
    }
}
