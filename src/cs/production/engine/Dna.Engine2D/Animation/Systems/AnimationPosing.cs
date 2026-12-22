// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct AnimationPosing : ISystem
{
    public static float BudgetShare => 0.018f;

    private readonly EntityQuery _playing;
    private readonly EntityQuery _parts;
    private readonly float _stepSeconds;

    public AnimationPosing(World world, float stepSeconds)
    {
        _playing = world.Query<AnimationPlaying>();
        _parts = world.Query<AnimationPart, Transform>().With<ChildOf>();
        _stepSeconds = stepSeconds;
    }

    public void Run(World world)
    {
        ref readonly var clips = ref world.Get<AnimationClips>();
        foreach (var table in _playing)
        {
            var playing = table.GetSpan<AnimationPlaying>();
            for (var row = 0; row < playing.Length; row++)
            {
                Advance(clips, ref playing[row]);
            }
        }

        PoseParts(
            clips,
            _parts,
            _stepSeconds);
    }

    public void Destroy()
    {
    }

    internal static void PoseParts(
        in AnimationClips clips,
        EntityQuery query,
        float stepSeconds)
    {
        foreach (var table in query)
        {
            var parts = table.GetSpan<AnimationPart>();
            var transforms = table.GetSpan<Transform>();
            var parents = table.GetTargets<ChildOf>();
            for (var row = 0; row < parts.Length; row++)
            {
                transforms[row].Matrix = Pose(
                    clips,
                    parents[row],
                    stepSeconds,
                    ref parts[row]);
            }
        }
    }

    private void Advance(in AnimationClips clips, ref AnimationPlaying playing)
    {
        playing.BlendSeconds = Math.Max(playing.BlendSeconds - _stepSeconds, 0);
        if (!clips.Has(playing.Clip))
        {
            return;
        }

        var durationSeconds = clips.GetDurationSeconds(playing.Clip);
        var seconds = playing.Seconds + (_stepSeconds * playing.Speed);
        if (!clips.IsLooping(playing.Clip))
        {
            playing.Seconds = Math.Clamp(seconds, 0, durationSeconds);
            return;
        }

        while (seconds >= durationSeconds)
        {
            seconds -= durationSeconds;
        }

        while (seconds < 0)
        {
            seconds += durationSeconds;
        }

        playing.Seconds = seconds;
    }

    private static AnimationPlaying GetPlaying(Entity parent)
    {
        var entity = parent;
        while (!entity.Has<AnimationPlaying>() && entity.Has<AnimationPart>() && entity.Has<ChildOf>())
        {
            entity = entity.GetTarget<ChildOf>();
        }

        return entity.Has<AnimationPlaying>() ? entity.Get<AnimationPlaying>() : default;
    }

    private static Matrix3x2 Pose(
        in AnimationClips clips,
        Entity parent,
        float stepSeconds,
        ref AnimationPart part)
    {
        var playing = GetPlaying(parent);
        clips.GetPose(
            playing.Clip,
            part.Track,
            playing.Seconds,
            out var angle,
            out var offset);
        var share = playing.BlendSeconds > 0 ? stepSeconds / (playing.BlendSeconds + stepSeconds) : 1;
        part.PosedAngle = float.Lerp(part.PosedAngle, angle, share);
        part.PosedOffset = Vector2.Lerp(part.PosedOffset, offset, share);
        var pivotToMiddle = Matrix3x2.CreateTranslation(-part.Pivot);
        var turn = Matrix3x2.CreateRotation(part.PosedAngle + part.AddedAngle);
        var parentMiddleToPivot = Matrix3x2.CreateTranslation(part.Joint + part.PosedOffset);
        return pivotToMiddle * turn * parentMiddleToPivot;
    }
}
