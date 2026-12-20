// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Running : ISystem
{
    private const float RunUnitsPerSecond = 340;
    private const float JumpUnitsPerSecond = 780;
    private const float GravityUnitsPerSecondSquared = 2200;

    private readonly EntityQuery _characters;

    public Running(World world)
    {
        _characters = world.Query<Controls, Character, Velocity>().With<Transform2D>();
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        var walls = world.Get<Walls>();
        var lowest = walls.Minimum + Characters.HalfSize;
        var highest = walls.Maximum - Characters.HalfSize;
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
                velocity.X = controls[row].RunDirection * RunUnitsPerSecond;
                if (character.IsOnGround && controls[row].IsJumping)
                {
                    velocity.Y = JumpUnitsPerSecond;
                }

                velocity.Y -= GravityUnitsPerSecondSquared * stepSeconds;

                ref var matrix = ref transforms[row].Matrix;
                var position = matrix.Translation + (velocity * stepSeconds);
                character.IsOnGround = position.Y <= lowest.Y;
                var isAtCeiling = position.Y >= highest.Y;
                if (character.IsOnGround || isAtCeiling)
                {
                    velocity.Y = 0;
                }

                matrix.Translation = Vector2.Clamp(position, lowest, highest);
            }
        }
    }

    public void Destroy()
    {
    }
}
