// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Chasing : ISystem
{
    public static float BudgetShare => 0.006f;

    private const float AimDistance = 1000;
    private const float ArrivedUnits = 1;

    private readonly EntityQuery _enemies;

    public Chasing(World world)
    {
        _enemies = world.Query<Chase, Enemy, Controls>().With<Character>().With<Transform>().Without<Hidden>();
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        ref readonly var routes = ref world.Get<Routes>();
        foreach (var table in _enemies)
        {
            var chases = table.GetSpan<Chase>();
            var enemies = table.GetSpan<Enemy>();
            var controls = table.GetSpan<Controls>();
            ReadOnlySpan<Character> characters = table.GetSpan<Character>();
            ReadOnlySpan<Transform> transforms = table.GetSpan<Transform>();
            for (var row = 0; row < chases.Length; row++)
            {
                ref var chase = ref chases[row];
                var isInSight = enemies[row].StepsInSight > 0;
                ChooseGoal(ref chase, isInSight);
                if (chase.Goal == ChaseGoal.Patrol)
                {
                    continue;
                }

                ref readonly var character = ref characters[row];
                var position = transforms[row].Matrix.Translation;
                var target = chase.Goal == ChaseGoal.Chase ? enemies[row].PlayerSeenAt : character.StartPosition;
                if (character.IsOnGround)
                {
                    FindRoute(
                        ref chase,
                        routes,
                        character,
                        stepSeconds,
                        position,
                        target);
                }

                var isCloseEnough = isInSight && Vector2.Distance(position, target) <= chase.StopDistance;
                var destination = GetDestination(
                    chase,
                    routes,
                    character,
                    position,
                    target.X,
                    isCloseEnough);
                Run(
                    ref controls[row],
                    character,
                    stepSeconds,
                    position,
                    destination,
                    isInSight);
                var isAtDestination = character.IsOnGround && MathF.Abs(destination - position.X) < ArrivedUnits;
                if (!isAtDestination || isCloseEnough)
                {
                    continue;
                }

                if (chase.Link != 0)
                {
                    controls[row].IsJumping = routes.Links[chase.Link].IsJump;
                }
                else if (isInSight)
                {
                    continue;
                }
                else if (chase.Goal == ChaseGoal.Chase)
                {
                    chase.StepsLeft--;
                }
                else
                {
                    chase.Goal = ChaseGoal.Patrol;
                    enemies[row].StepsPatrolled = enemies[row].StepsPerTurn / 2;
                }
            }
        }
    }

    public void Destroy()
    {
    }

    private static void ChooseGoal(ref Chase chase, bool isInSight)
    {
        if (isInSight)
        {
            chase.Goal = ChaseGoal.Chase;
            chase.StepsLeft = chase.StepsUntilGivingUp;
        }
        else if (chase.Goal == ChaseGoal.Chase && chase.StepsLeft <= 0)
        {
            chase.Goal = ChaseGoal.Return;
        }
    }

    private static void FindRoute(
        ref Chase chase,
        in Routes routes,
        in Character character,
        float stepSeconds,
        Vector2 position,
        Vector2 target)
    {
        var up = new Vector2(-character.Across.Y, character.Across.X);
        var surface = SurfaceFunctions.Find(routes, position - (up * CharacterFunctions.HalfSize.Y));
        var targetSurface = SurfaceFunctions.Find(routes, target - new Vector2(0, CharacterFunctions.HalfSize.Y));
        if (surface == chase.Surface && targetSurface == chase.TargetSurface)
        {
            return;
        }

        chase.Surface = surface;
        chase.TargetSurface = targetSurface;
        chase.Link = surface == targetSurface ? 0 : RouteFunctions.FindFirstLink(
            routes,
            character,
            stepSeconds,
            surface,
            position.X,
            targetSurface,
            target.X);
    }

    private static float GetDestination(
        in Chase chase,
        in Routes routes,
        in Character character,
        Vector2 position,
        float targetX,
        bool isCloseEnough)
    {
        if (!character.IsOnGround)
        {
            return chase.Link == 0 ? position.X : GetDestinationInAir(routes.Links[chase.Link], position);
        }

        if (isCloseEnough || chase.Surface == 0)
        {
            return position.X;
        }

        if (chase.Link != 0)
        {
            return routes.Links[chase.Link].TakeoffX;
        }

        ref readonly var surface = ref routes.Surfaces[chase.Surface];
        var halfWidth = MathF.Min(CharacterFunctions.HalfSize.X, (surface.Right - surface.Left) / 2);
        return Math.Clamp(targetX, surface.Left + halfWidth, surface.Right - halfWidth);
    }

    private static float GetDestinationInAir(in SurfaceLink link, Vector2 position)
    {
        var feetHeight = position.Y - CharacterFunctions.HalfSize.Y;
        return feetHeight < link.LandingHeight ? link.BesideLandingX : link.LandingX;
    }

    private static void Run(
        ref Controls controls,
        in Character character,
        float stepSeconds,
        Vector2 position,
        float destination,
        bool isInSight)
    {
        var unitsPerStep = MathF.Max(character.RunUnitsPerSecond * stepSeconds, 1);
        controls.RunDirection = Math.Clamp((destination - position.X) / unitsPerStep, -1, 1);
        controls.IsJumping = false;
        if (!isInSight)
        {
            var isRunning = MathF.Abs(destination - position.X) >= ArrivedUnits;
            var aimDirection = isRunning ? new Vector2(MathF.Sign(destination - position.X), 0) : character.AimDirection;
            controls.AimAt = position + (aimDirection * AimDistance);
        }
    }
}
