// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct MoveCharacters : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.2);

    private const float RunUnitsPerSecond = 340;
    private const float JumpUnitsPerSecond = 780;
    private const float GravityUnitsPerSecondSquared = 2200;
    private const int MostHitsInAStep = 3;
    private const float PushKeptEachStep = 0.8f;
    private const float SlowestPushUnitsPerSecond = 1;
    private const float SteepestGroundNormalY = 0.5f;
    private const float GroundReachUnits = 12;
    private const float TurnEachStep = 0.1f;

    private readonly EntityQuery _characters;
    private readonly Vector2 _turnEachStep;

    public MoveCharacters(World world)
    {
        _characters = world.Query<Controls, Character, Velocity>().With<Transform2D>().Without<Hidden>();
        var (sin, cos) = Maths.SinCos(TurnEachStep);
        _turnEachStep = new Vector2(cos, sin);
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        ref readonly var level = ref world.Get<CollisionLevel>();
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
                    character.GroundNormal = Vector2.Zero;
                }

                var displacement = GetDisplacement(ref velocity, character.GroundNormal, stepSeconds);
                var wasOnGround = character.IsOnGround;
                var position = transforms[row].Matrix.Translation;
                character.GroundNormal = MoveUntilStopped(
                    level,
                    ref position,
                    ref velocity,
                    character.Across,
                    displacement);
                if (wasOnGround && !character.IsOnGround)
                {
                    character.GroundNormal = KeepOnGround(level, ref position, character.Across);
                }

                TurnTowardTheGround(
                    level,
                    ref position,
                    ref character.Across,
                    character.GroundNormal);
                transforms[row].Matrix = CharacterFunctions.GetMatrix(position, character);
            }
        }
    }

    public void Destroy()
    {
    }

    private static Vector2 GetDisplacement(
        ref Vector2 velocity,
        Vector2 groundNormal,
        float stepSeconds)
    {
        if (groundNormal == Vector2.Zero)
        {
            velocity.Y -= GravityUnitsPerSecondSquared * stepSeconds;
            return velocity * stepSeconds;
        }

        velocity.Y = 0;
        var alongTheGround = new Vector2(groundNormal.Y, -groundNormal.X);
        return alongTheGround * (velocity.X * stepSeconds);
    }

    private static Vector2 MoveUntilStopped(
        in CollisionLevel level,
        ref Vector2 position,
        ref Vector2 velocity,
        Vector2 across,
        Vector2 displacement)
    {
        var groundNormal = Vector2.Zero;
        for (var hitCount = 0; hitCount < MostHitsInAStep; hitCount++)
        {
            var isHit = level.TryHitBox(
                position,
                CharacterFunctions.HalfSize,
                across,
                displacement,
                out var hit);
            if (!isHit)
            {
                break;
            }

            var target = position + displacement;
            position = hit.Position;
            displacement = target - position;
            displacement -= hit.Normal * Vector2.Dot(displacement, hit.Normal);
            var velocityIntoIt = Vector2.Dot(velocity, hit.Normal);
            if (velocityIntoIt < 0)
            {
                velocity -= hit.Normal * velocityIntoIt;
            }

            if (hit.Normal.Y > SteepestGroundNormalY)
            {
                groundNormal = hit.Normal;
            }
        }

        position += displacement;
        return groundNormal;
    }

    private static Vector2 KeepOnGround(
        in CollisionLevel level,
        ref Vector2 position,
        Vector2 across)
    {
        var isHit = level.TryHitBox(
            position,
            CharacterFunctions.HalfSize,
            across,
            new Vector2(0, -GroundReachUnits),
            out var hit);
        if (!isHit || hit.Normal.Y <= SteepestGroundNormalY)
        {
            return Vector2.Zero;
        }

        position = hit.Position;
        return hit.Normal;
    }

    private void TurnTowardTheGround(
        in CollisionLevel level,
        ref Vector2 position,
        ref Vector2 across,
        Vector2 groundNormal)
    {
        var target = groundNormal == Vector2.Zero ? Vector2.UnitX : new Vector2(groundNormal.Y, -groundNormal.X);
        var turned = TurnToward(across, target);
        if (turned == across)
        {
            return;
        }

        Span<Vector2> pivots = stackalloc Vector2[4];
        pivots[0] = new Vector2(0, -1);
        pivots[1] = new Vector2(-1, -1);
        pivots[2] = new Vector2(1, -1);
        pivots[3] = Vector2.Zero;
        var halfSize = CharacterFunctions.HalfSize;
        foreach (var pivot in pivots)
        {
            var pivotInWorld = position + GetFromCenter(across, pivot * halfSize);
            var center = pivotInWorld - GetFromCenter(turned, pivot * halfSize);
            if (!level.OverlapsBox(center, halfSize, turned))
            {
                position = center;
                across = turned;
                return;
            }
        }
    }

    private Vector2 TurnToward(Vector2 across, Vector2 target)
    {
        var cos = Vector2.Dot(across, target);
        var sin = (across.X * target.Y) - (across.Y * target.X);
        if (cos >= _turnEachStep.X)
        {
            return target;
        }

        var step = sin < 0 ? new Vector2(_turnEachStep.X, -_turnEachStep.Y) : _turnEachStep;
        var turned = new Vector2((across.X * step.X) - (across.Y * step.Y), (across.X * step.Y) + (across.Y * step.X));
        return Vector2.Normalize(turned);
    }

    private static Vector2 GetFromCenter(Vector2 across, Vector2 alongAcrossAndUp)
    {
        var up = new Vector2(-across.Y, across.X);
        return (across * alongAcrossAndUp.X) + (up * alongAcrossAndUp.Y);
    }
}
