// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct MoveCharacters : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.1);

    private const float RunUnitsPerSecond = 340;
    private const float JumpUnitsPerSecond = 780;
    private const float GravityUnitsPerSecondSquared = 2200;
    private const int MostHitsInAStep = 2;
    private const float PushKeptEachStep = 0.8f;
    private const float SlowestPushUnitsPerSecond = 1;

    private readonly EntityQuery _characters;

    public MoveCharacters(World world)
    {
        _characters = world.Query<Controls, Character, Velocity>().With<Transform2D>().Without<Hidden>();
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        ref readonly var blocks = ref world.Get<CollisionBoxes>();
        foreach (var table in _characters)
        {
            ReadOnlySpan<Controls> controls = table.GetSpan<Controls>();
            var characters = table.GetSpan<Character>();
            var velocities = table.GetSpan<Velocity>();
            var transforms = table.GetSpan<Transform2D>();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                ref var velocity = ref velocities[row].UnitsPerSecond;
                velocity.X = (controls[row].RunDirection * RunUnitsPerSecond) + character.PushUnitsPerSecond;
                character.PushUnitsPerSecond *= PushKeptEachStep;
                if (MathF.Abs(character.PushUnitsPerSecond) < SlowestPushUnitsPerSecond)
                {
                    character.PushUnitsPerSecond = 0;
                }

                if (character.IsOnGround && controls[row].IsJumping)
                {
                    velocity.Y = JumpUnitsPerSecond;
                }

                velocity.Y -= GravityUnitsPerSecondSquared * stepSeconds;

                ref var matrix = ref transforms[row].Matrix;
                var position = matrix.Translation;
                character.IsOnGround = MoveUntilStopped(
                    blocks,
                    ref position,
                    ref velocity,
                    stepSeconds);
                matrix.Translation = position;
            }
        }
    }

    public void Destroy()
    {
    }

    private static bool MoveUntilStopped(
        in CollisionBoxes blocks,
        ref Vector2 position,
        ref Vector2 velocity,
        float stepSeconds)
    {
        var isOnGround = false;
        var displacement = velocity * stepSeconds;
        for (var hitCount = 0; hitCount < MostHitsInAStep; hitCount++)
        {
            var isHit = blocks.TryHitBox(
                position,
                CharacterFunctions.HalfSize,
                displacement,
                out var hit);
            if (!isHit)
            {
                break;
            }

            var target = position + displacement;
            position = hit.Position;
            displacement = target - position;
            if (hit.Normal.X != 0)
            {
                displacement.X = 0;
                velocity.X = 0;
            }
            else
            {
                displacement.Y = 0;
                velocity.Y = 0;
                isOnGround |= hit.Normal.Y > 0;
            }
        }

        position += displacement;
        return isOnGround;
    }
}
