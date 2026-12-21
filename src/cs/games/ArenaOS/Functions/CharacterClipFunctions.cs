// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class CharacterClipFunctions
{
    private const float Lean = -0.08f;
    private const float Stride = 0.6f;
    private const float ArmSwing = 0.5f;
    private const float TuckedFrontLeg = 0.9f;
    private const float TuckedBackLeg = 0.3f;
    private const float RaisedArm = -2.4f;
    private const float HighRaisedArm = -2.8f;
    private const float StretchedFrontLeg = 0.35f;
    private const float StretchedBackLeg = -0.5f;

    public static CharacterClips Add(in AnimationClips clips)
    {
        return new CharacterClips
        {
            Idle = AddIdle(clips),
            Run = AddRun(clips),
            Jump = AddJump(clips),
            Fall = AddFall(clips)
        };
    }

    private static AnimationClip AddIdle(in AnimationClips clips)
    {
        var down = new Vector2(0, -1);
        ReadOnlySpan<AnimationKey> keys =
        [
            AnimationKey.Create(Parts.Body, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.Body, 0.6f, 0, down),
            AnimationKey.Create(Parts.Head, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.Head, 0.6f, 0, down),
            AnimationKey.Create(Parts.BackArm, 0, 0.06f, Vector2.Zero),
            AnimationKey.Create(Parts.BackArm, 0.6f, -0.06f, down),
            AnimationKey.Create(Parts.GunArm, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.GunArm, 0.6f, 0, down)
        ];
        return Add(clips, 1.2f, isLooping: true, keys);
    }

    private static AnimationClip AddRun(in AnimationClips clips)
    {
        var up = new Vector2(0, 1.5f);
        var ahead = new Vector2(1, 0);
        ReadOnlySpan<AnimationKey> keys =
        [
            AnimationKey.Create(Parts.Body, 0, Lean, Vector2.Zero),
            AnimationKey.Create(Parts.Body, 0.125f, Lean, up),
            AnimationKey.Create(Parts.Body, 0.25f, Lean, Vector2.Zero),
            AnimationKey.Create(Parts.Body, 0.375f, Lean, up),
            AnimationKey.Create(Parts.Head, 0, 0, ahead),
            AnimationKey.Create(Parts.Head, 0.125f, 0, ahead + up),
            AnimationKey.Create(Parts.Head, 0.25f, 0, ahead),
            AnimationKey.Create(Parts.Head, 0.375f, 0, ahead + up),
            AnimationKey.Create(Parts.FrontLeg, 0, Stride, Vector2.Zero),
            AnimationKey.Create(Parts.FrontLeg, 0.25f, -Stride, Vector2.Zero),
            AnimationKey.Create(Parts.BackLeg, 0, -Stride, Vector2.Zero),
            AnimationKey.Create(Parts.BackLeg, 0.25f, Stride, Vector2.Zero),
            AnimationKey.Create(Parts.BackArm, 0, ArmSwing, Vector2.Zero),
            AnimationKey.Create(Parts.BackArm, 0.25f, -ArmSwing, Vector2.Zero),
            AnimationKey.Create(Parts.GunArm, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.GunArm, 0.125f, 0, up),
            AnimationKey.Create(Parts.GunArm, 0.25f, 0, Vector2.Zero),
            AnimationKey.Create(Parts.GunArm, 0.375f, 0, up)
        ];
        return Add(clips, 0.5f, isLooping: true, keys);
    }

    private static AnimationClip AddJump(in AnimationClips clips)
    {
        var up = new Vector2(0, 1);
        ReadOnlySpan<AnimationKey> keys =
        [
            AnimationKey.Create(Parts.Body, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.Body, 0.25f, 0, up),
            AnimationKey.Create(Parts.Head, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.Head, 0.25f, 0, up),
            AnimationKey.Create(Parts.FrontLeg, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.FrontLeg, 0.25f, TuckedFrontLeg, 3 * up),
            AnimationKey.Create(Parts.BackLeg, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.BackLeg, 0.25f, TuckedBackLeg, 2 * up),
            AnimationKey.Create(Parts.BackArm, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.BackArm, 0.25f, RaisedArm, up),
            AnimationKey.Create(Parts.GunArm, 0, 0, Vector2.Zero),
            AnimationKey.Create(Parts.GunArm, 0.25f, 0, up)
        ];
        return Add(clips, 0.25f, isLooping: false, keys);
    }

    private static AnimationClip AddFall(in AnimationClips clips)
    {
        var up = new Vector2(0, 1);
        ReadOnlySpan<AnimationKey> keys =
        [
            AnimationKey.Create(Parts.Body, 0, 0, up),
            AnimationKey.Create(Parts.Body, 0.4f, 0, Vector2.Zero),
            AnimationKey.Create(Parts.Head, 0, 0, up),
            AnimationKey.Create(Parts.Head, 0.4f, 0, Vector2.Zero),
            AnimationKey.Create(Parts.FrontLeg, 0, TuckedFrontLeg, 3 * up),
            AnimationKey.Create(Parts.FrontLeg, 0.4f, StretchedFrontLeg, Vector2.Zero),
            AnimationKey.Create(Parts.BackLeg, 0, TuckedBackLeg, 2 * up),
            AnimationKey.Create(Parts.BackLeg, 0.4f, StretchedBackLeg, Vector2.Zero),
            AnimationKey.Create(Parts.BackArm, 0, RaisedArm, up),
            AnimationKey.Create(Parts.BackArm, 0.4f, HighRaisedArm, Vector2.Zero),
            AnimationKey.Create(Parts.GunArm, 0, 0, up),
            AnimationKey.Create(Parts.GunArm, 0.4f, 0, Vector2.Zero)
        ];
        return Add(clips, 0.4f, isLooping: false, keys);
    }

    private static AnimationClip Add(
        in AnimationClips clips,
        float durationSeconds,
        bool isLooping,
        ReadOnlySpan<AnimationKey> keys)
    {
        var options = new AnimationClipOptions
        {
            DurationSeconds = durationSeconds,
            IsLooping = isLooping
        };
        return clips.Add(options, keys).Value;
    }
}
