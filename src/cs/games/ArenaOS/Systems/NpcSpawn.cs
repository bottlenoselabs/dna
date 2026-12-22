// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct NpcSpawn : ISystem
{
    private readonly EntityQuery _charactersThatAreOut;

    public NpcSpawn(World world)
    {
        _charactersThatAreOut = CharacterFunctions.Query(world).With<Hidden>();
    }

    public void Run(World world)
    {
        foreach (var table in _charactersThatAreOut)
        {
            var characters = table.GetSpan<Character>();
            var transforms = table.GetSpan<Transform>();
            var velocities = table.GetSpan<Velocity>();
            var entities = table.GetEntities();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                character.StepsUntilBack--;
                if (character.StepsUntilBack > 0)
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
                    entities[row].Get<Enemy>().StepsInSight = 0;
                }

                _ = entities[row].Remove<Hidden>();
            }
        }
    }

    public void Destroy()
    {
    }
}
