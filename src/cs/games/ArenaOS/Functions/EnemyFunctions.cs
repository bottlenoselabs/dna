// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

public static class EnemyFunctions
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
    private const float NearestStopDistance = 110;
    private const float UnitsBetweenStopDistances = 30;
    private const int StopDistanceCount = 4;

    internal static Entity Create(
        World world,
        SpriteImage image,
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
            FullHealth = CharacterFunctions.FullHealth,
            Health = CharacterFunctions.FullHealth
        };
        return CharacterFunctions.Create(
            world,
            image,
            position,
            character,
            GunFunctions.CreateRifle()).Set(enemy);
    }

    internal static void MatchMap(World world)
    {
        ref readonly var map = ref world.Get<Map>();
        var image = world.Get<Crowd>().Image;
        var characterTables = world.Query<Character>().With<InMap>();
        var characterCount = characterTables.Count;
        var unmatched = Memory.LocalStack.CreateArrayBounded<Entity>(characterCount);
        foreach (var table in characterTables)
        {
            foreach (var entity in table.GetEntities())
            {
                _ = unmatched.Add(entity);
            }
        }

        var enemyCount = 0;
        var chaserCount = 0;
        foreach (ref readonly var mapEntity in map.Entities)
        {
            var kind = map.GetKindName(mapEntity.Kind);
            if (kind == MapFunctions.Player)
            {
                continue;
            }

            var isChaser = kind == MapFunctions.Chaser;
            var position = MapFunctions.GetPosition(map, mapEntity);
            if (!TryTakeMatch(unmatched, position, isChaser))
            {
                var enemy = Create(
                    world,
                    image,
                    position,
                    (StepsPerTurn / 2) + (enemyCount * StepsPerTurn)).Add<InMap>();
                if (isChaser)
                {
                    var stopDistance = NearestStopDistance + (chaserCount % StopDistanceCount * UnitsBetweenStopDistances);
                    _ = enemy.Set(CreateChase(stopDistance));
                }
            }

            enemyCount++;
            chaserCount += isChaser ? 1 : 0;
        }

        foreach (var entity in unmatched)
        {
            entity.Destroy();
        }

        unmatched.Destroy();
    }

    public static int Spawn(
        [EndsRef] World world,
        SpriteImage image,
        int count)
    {
        ref readonly var map = ref world.Get<Map>();
        var spawnedCount = 0;
        while (spawnedCount < count)
        {
            var countBefore = spawnedCount;
            foreach (ref readonly var mapEntity in map.Entities)
            {
                if (spawnedCount == count || map.GetKindName(mapEntity.Kind) == MapFunctions.Player)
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
                break;
            }
        }

        return spawnedCount;
    }

    public static Chase CreateChase(float stopDistance)
    {
        return new Chase
        {
            StopDistance = stopDistance,
            StepsUntilGivingUp = StepsUntilGivingUp
        };
    }

    private static bool TryTakeMatch(
        ArrayBounded<Entity> enemies,
        Vector2 startPosition,
        bool isChaser)
    {
        for (var i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].Get<Character>().StartPosition == startPosition && enemies[i].Has<Chase>() == isChaser)
            {
                enemies.RemoveAt(i);
                return true;
            }
        }

        return false;
    }
}
