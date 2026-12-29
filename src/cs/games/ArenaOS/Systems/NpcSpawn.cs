// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct NpcSpawn : ISystem
{
    private readonly EntityQuery _characters;
    private readonly EntityQuery _charactersThatAreOut;

    public NpcSpawn(World world)
    {
        _characters = CharacterFunctions.Query(world);
        _charactersThatAreOut = CharacterFunctions.Query(world).With<Hidden>();
    }

    public void Run(World world)
    {
        var isCounted = MatchFunctions.IsCounted(world);
        var isStarting = isCounted && world.Get<Match>().IsStarting;
        if (isCounted && !isStarting)
        {
            return;
        }

        foreach (var table in isStarting ? _characters : _charactersThatAreOut)
        {
            var characters = table.GetSpan<Character>();
            var transforms = table.GetSpan<Transform>();
            var velocities = table.GetSpan<Velocity>();
            var entities = table.GetEntities();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                if (character.Health > 0 && !table.Has<Hidden>())
                {
                    character.Health = character.FullHealth;
                    continue;
                }

                character.StepsUntilBack--;
                if (!isStarting && character.StepsUntilBack > 0)
                {
                    continue;
                }

                character.Health = character.FullHealth;
                character.PushUnitsPerSecond = 0;
                character.Across = Vector2.UnitX;
                character.GroundNormal = Vector2.Zero;
                transforms[row].Matrix = CharacterFunctions.GetMatrix(character.StartPosition, character);
                velocities[row].UnitsPerSecond = Vector2.Zero;
                if (entities[row].Has<Enemy>())
                {
                    ref var enemy = ref entities[row].Get<Enemy>();
                    enemy.StepsInSight = 0;
                    enemy.StepsPatrolled = enemy.StepsPerTurn / 2;
                }

                if (entities[row].Has<Chase>())
                {
                    ref var chase = ref entities[row].Get<Chase>();
                    chase = EnemyFunctions.CreateChase(chase.StopDistance) with { StepsUntilGivingUp = chase.StepsUntilGivingUp };
                }

                if (table.Has<Hidden>())
                {
                    _ = entities[row].Remove<Hidden>();
                }
            }
        }
    }

    public void Destroy()
    {
    }
}
