// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Rounds : ISystem
{
    private readonly EntityQuery _enemies;

    public Rounds(World world)
    {
        _enemies = world.Query<Character>().With<Enemy>();
    }

    public void Run(World world)
    {
        ref var round = ref world.Get<Round>();
        round.IsStarting = false;
        round.EnemyCount = CountEnemies();
        if (!RoundFunctions.IsCounted(world))
        {
            round = new Round
            {
                EnemyCount = round.EnemyCount,
                IsStarting = true,
                IsEditing = round.IsEditing
            };
            return;
        }

        if (round.Result != RoundResult.None)
        {
            round.StepsSinceEnd++;
            return;
        }

        round.StepCount++;
        round.HadEnemies |= round.EnemyCount > 0;
        if (world.Get<CameraTarget>().Entity.Get<Character>().Health <= 0)
        {
            round.Result = RoundResult.Lost;
        }
        else if (round.HadEnemies && round.EnemyCount == 0)
        {
            round.Result = RoundResult.Won;
        }
    }

    public void Destroy()
    {
    }

    private int CountEnemies()
    {
        var count = 0;
        foreach (var table in _enemies)
        {
            foreach (ref readonly var character in table.GetSpan<Character>())
            {
                count += character.Health > 0 ? 1 : 0;
            }
        }

        return count;
    }
}
