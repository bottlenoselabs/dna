// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Matches : ISystem
{
    private readonly EntityQuery _enemies;
    private readonly EntityQuery _players;

    public Matches(World world)
    {
        _enemies = world.Query<Character>().With<Enemy>();
        _players = world.Query<Character>().With<Player>();
    }

    public void Run(World world)
    {
        ref var match = ref world.Get<Match>();
        match.IsStarting = false;
        match.EnemyCount = CountInArena(_enemies);
        if (!MatchFunctions.IsCounted(world))
        {
            match = new Match
            {
                EnemyCount = match.EnemyCount,
                IsStarting = true,
                IsEditing = match.IsEditing
            };
            return;
        }

        if (match.Result != MatchResult.None)
        {
            match.StepsSinceEnd++;
            return;
        }

        match.StepCount++;
        match.HadEnemies |= match.EnemyCount > 0;
        if (CountInArena(_players) == 0)
        {
            match.Result = MatchResult.Lost;
        }
        else if (match.HadEnemies && match.EnemyCount == 0)
        {
            match.Result = MatchResult.Won;
        }
    }

    public void Destroy()
    {
    }

    private static int CountInArena(EntityQuery characters)
    {
        var count = 0;
        foreach (var table in characters)
        {
            foreach (ref readonly var character in table.GetSpan<Character>())
            {
                count += character.Health > 0 ? 1 : 0;
            }
        }

        return count;
    }
}
