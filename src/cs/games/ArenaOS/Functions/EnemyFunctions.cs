// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class EnemyFunctions
{
    public const int StepsPerTurn = 56;

    private const float RunUnitsPerSecond = 170;
    private const float SightDistance = 380;
    private const int StepsUntilShooting = 30;
    private const int ShotsPerBurst = 3;
    private const int StepsBetweenBursts = 60;
    private const float AimRadiansPerStep = 0.12f;
    private const int StepsPerJump = 150;

    public static Entity Create(
        World world,
        GpuTexture image,
        Vector2 position,
        int stepsPatrolled)
    {
        var enemy = new Enemy
        {
            SightDistance = SightDistance,
            StepsUntilShooting = StepsUntilShooting,
            ShotsPerBurst = ShotsPerBurst,
            StepsBetweenBursts = StepsBetweenBursts,
            AimRadiansPerStep = AimRadiansPerStep,
            StepsPerTurn = StepsPerTurn,
            StepsPerJump = StepsPerJump,
            StepsPatrolled = stepsPatrolled
        };
        var character = new Character
        {
            RunUnitsPerSecond = RunUnitsPerSecond,
            JumpUnitsPerSecond = CharacterFunctions.JumpUnitsPerSecond,
            FullHealth = CharacterFunctions.FullHealth
        };
        return CharacterFunctions.Create(
            world,
            image,
            position,
            character,
            GunFunctions.CreateRifle()).Set(enemy);
    }
}
