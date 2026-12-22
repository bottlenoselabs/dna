// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Orbiting : ISystem
{
    private readonly EntityQuery _planets;
    private readonly EntityQuery _moons;

    public static float BudgetShare => 0.005f;

    public Orbiting(World world)
    {
        var orbits = world.Query<Orbit, SpacePosition>();
        _planets = orbits.Without<ChildOf>();
        _moons = orbits.With<ChildOf>();
    }

    public void Run(World world)
    {
        MoveTo(world.Get<Climate>().StepCount + 1);
    }

    public void MoveTo(long step)
    {
        foreach (var table in _planets)
        {
            ReadOnlySpan<Orbit> orbits = table.GetSpan<Orbit>();
            var positions = table.GetSpan<SpacePosition>();
            for (var row = 0; row < orbits.Length; row++)
            {
                positions[row].MoveTo(orbits[row].GetFromCenter(step));
            }
        }

        foreach (var table in _moons)
        {
            ReadOnlySpan<Orbit> orbits = table.GetSpan<Orbit>();
            var planets = table.GetTargets<ChildOf>();
            var positions = table.GetSpan<SpacePosition>();
            for (var row = 0; row < orbits.Length; row++)
            {
                var planet = planets[row].Get<SpacePosition>().AfterStep;
                positions[row].MoveTo(planet + orbits[row].GetFromCenter(step));
            }
        }
    }

    public void Destroy()
    {
    }
}
