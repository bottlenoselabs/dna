// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct NpcBehavior : ISystem
{
    public static float BudgetShare => 0.006f;

    private const float AimDistance = 1000;

    private readonly EntityQuery _enemies;
    private readonly EntityQuery _players;

    public NpcBehavior(World world)
    {
        _enemies = world.Query<Enemy, Controls, Character>().With<Gun>().With<Transform>().Without<Hidden>();
        _players = world.Query<Transform>().With<Player>().Without<Hidden>();
    }

    public void Run(World world)
    {
        ref readonly var level = ref world.Get<CollisionLevel>();
        var isPlayerInArena = TryFindPlayer(out var playerPosition);
        foreach (var table in _enemies)
        {
            var enemies = table.GetSpan<Enemy>();
            var controls = table.GetSpan<Controls>();
            ReadOnlySpan<Character> characters = table.GetSpan<Character>();
            ReadOnlySpan<Gun> guns = table.GetSpan<Gun>();
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            for (var row = 0; row < enemies.Length; row++)
            {
                ref var enemy = ref enemies[row];
                var position = transforms[row].Matrix.Translation;
                var enemyToPlayer = playerPosition - position;
                var isInSight = isPlayerInArena && IsInSight(
                    level,
                    position,
                    enemyToPlayer,
                    enemy.SightDistance);
                enemy.StepsInSight = isInSight ? enemy.StepsInSight + 1 : 0;
                controls[row] = Patrol(ref enemy, position);
                if (isInSight)
                {
                    enemy.PlayerSeenAt = playerPosition;
                    Attack(
                        ref controls[row],
                        enemy,
                        guns[row],
                        characters[row].AimDirection,
                        position,
                        enemyToPlayer);
                }
            }
        }
    }

    public void Destroy()
    {
    }

    private bool TryFindPlayer(out Vector2 position)
    {
        foreach (var table in _players)
        {
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            if (transforms.Length > 0)
            {
                position = transforms[0].Matrix.Translation;
                return true;
            }
        }

        position = default;
        return false;
    }

    private static bool IsInSight(
        in CollisionLevel level,
        Vector2 position,
        Vector2 enemyToPlayer,
        float sightDistance)
    {
        var distanceSquared = enemyToPlayer.LengthSquared();
        return distanceSquared > 0
            && distanceSquared <= sightDistance * sightDistance
            && !level.TryHitSegment(position, enemyToPlayer, out _);
    }

    private static Controls Patrol(ref Enemy enemy, Vector2 position)
    {
        enemy.StepsPatrolled++;
        var isRunningRight = enemy.StepsPatrolled / Math.Max(1, enemy.StepsPerTurn) % 2 == 0;
        var direction = isRunningRight ? Vector2.UnitX : -Vector2.UnitX;
        return new Controls
        {
            RunDirection = direction.X * enemy.PatrolRunShare,
            IsJumping = enemy.StepsPatrolled % Math.Max(1, enemy.StepsPerJump) == 0,
            AimAt = position + (direction * AimDistance)
        };
    }

    private static void Attack(
        ref Controls controls,
        in Enemy enemy,
        in Gun gun,
        Vector2 aimDirection,
        Vector2 position,
        Vector2 enemyToPlayer)
    {
        var (sin, cos) = Maths.SinCos(enemy.AimRadiansPerStep);
        var turned = Directions.TurnToward(aimDirection, Vector2.Normalize(enemyToPlayer), new Vector2(cos, sin));
        controls.AimAt = position + (turned * AimDistance);

        var stepsShooting = enemy.StepsInSight - enemy.StepsUntilShooting;
        var stepsPerBurst = enemy.ShotsPerBurst * gun.StepsBetweenShots;
        var stepsPerBurstAndPause = Math.Max(1, stepsPerBurst + enemy.StepsBetweenBursts);
        controls.IsShooting = stepsShooting >= 0 && stepsShooting % stepsPerBurstAndPause < stepsPerBurst;
    }
}
