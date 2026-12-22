// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Effects : ISystem
{
    public static float BudgetShare => 0.006f;

    private readonly EntityQuery _effects;

    public Effects(World world)
    {
        _effects = world.Query<SpriteAnimation>();
    }

    public void Run(World world)
    {
        foreach (var table in _effects)
        {
            ReadOnlySpan<SpriteAnimation> animations = table.GetSpan<SpriteAnimation>();
            var entities = table.GetEntities();
            for (var row = 0; row < animations.Length; row++)
            {
                if (animations[row].HasEnded)
                {
                    entities[row].Destroy();
                }
            }
        }
    }

    public void Destroy()
    {
    }
}
