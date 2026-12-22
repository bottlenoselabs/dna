// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct AnimateCharacters : ISystem
{
    public static float BudgetShare => 0.006f;

    private const float RunClipUnitsPerSecond = 340;
    private const float StillUnitsPerSecond = 10;
    private const float BlendSeconds = 0.1f;

    private readonly EntityQuery _characters;
    private readonly EntityQuery _gunArms;

    public AnimateCharacters(World world)
    {
        _characters = world.Query<Character, Velocity, AnimationPlaying>().Without<Hidden>();
        _gunArms = world.Query<GunArm, AnimationPart>().With<ChildOf>();
    }

    public void Run(World world)
    {
        ref readonly var clips = ref world.Get<CharacterClips>();
        foreach (var table in _characters)
        {
            ReadOnlySpan<Character> characters = table.GetSpan<Character>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            var playing = table.GetSpan<AnimationPlaying>();
            for (var row = 0; row < characters.Length; row++)
            {
                Play(
                    clips,
                    characters[row],
                    velocities[row].UnitsPerSecond,
                    ref playing[row]);
            }
        }

        foreach (var table in _gunArms)
        {
            var parts = table.GetSpan<AnimationPart>();
            var characters = table.GetTargets<ChildOf>();
            for (var row = 0; row < parts.Length; row++)
            {
                parts[row].AddedAngle = GetAimAngle(characters[row].Get<Character>());
            }
        }
    }

    public void Destroy()
    {
    }

    private static void Play(
        in CharacterClips clips,
        in Character character,
        Vector2 velocity,
        ref AnimationPlaying playing)
    {
        var clip = GetClip(
            clips,
            character,
            velocity);
        if (playing.Clip != clip)
        {
            playing = AnimationPlaying.Create(clip, BlendSeconds);
        }

        if (clip == clips.Run)
        {
            var facing = character.AimDirection.X < 0 ? -1 : 1;
            playing.Speed = velocity.X * facing / RunClipUnitsPerSecond;
        }
    }

    private static AnimationClip GetClip(
        in CharacterClips clips,
        in Character character,
        Vector2 velocity)
    {
        if (!character.IsOnGround)
        {
            return velocity.Y > 0 ? clips.Jump : clips.Fall;
        }

        return MathF.Abs(velocity.X) > StillUnitsPerSecond ? clips.Run : clips.Idle;
    }

    private static float GetAimAngle(in Character character)
    {
        var facing = character.AimDirection.X < 0 ? -1 : 1;
        var forward = character.Across * facing;
        var up = new Vector2(-character.Across.Y, character.Across.X);
        var aim = character.AimDirection;
        return Maths.Atan2(Vector2.Dot(aim, up), Vector2.Dot(aim, forward));
    }
}
