// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class EnemyFunctions
{
    public const int StepsPerTurn = 56;

    private const float RunUnitsPerSecond = 260;
    private const float PatrolUnitsPerSecond = 170;
    private const int StepsUntilGivingUp = 180;
    private const float SightDistance = 380;
    private const int StepsUntilShooting = 30;
    private const int ShotsPerBurst = 3;
    private const int StepsBetweenBursts = 60;
    private const float AimRadiansPerStep = 0.12f;
    private const int StepsPerJump = 150;
    private const float SpawnedStopDistance = 150;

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
            PatrolRunShare = PatrolUnitsPerSecond / RunUnitsPerSecond,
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

    public static void Spawn(
        World world,
        GpuTexture image,
        int count)
    {
        ref readonly var map = ref world.Get<Map>();
        var spawnedCount = 0;
        while (spawnedCount < count)
        {
            var countBefore = spawnedCount;
            foreach (ref readonly var mapEntity in map.Entities)
            {
                if (spawnedCount == count || map.GetKindName(mapEntity.Kind).SequenceEqual(MapFunctions.Player))
                {
                    continue;
                }

                var enemy = Create(
                    world,
                    image,
                    MapFunctions.GetPosition(map, mapEntity),
                    spawnedCount * StepsPerTurn);
                _ = enemy.Set(CreateChase(SpawnedStopDistance));
                spawnedCount++;
            }

            if (spawnedCount == countBefore)
            {
                return;
            }
        }
    }

    public static Chase CreateChase(float stopDistance)
    {
        return new Chase
        {
            StopDistance = stopDistance,
            StepsUntilGivingUp = StepsUntilGivingUp
        };
    }
}
