// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Sky
{
    public float Spin { get; private set; }

    public float StepFraction { get; private set; }

    public Vector3 HomePosition { get; private set; }

    public readonly Quaternion SpaceToPlanet => Quaternion.CreateFromAxisAngle(Vector3.UnitY, Spin) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, Sun.TiltOfThePlanet);

    public readonly Vector3 SunPosition => Vector3.Transform(-HomePosition, SpaceToPlanet);

    public void Update(
        World world,
        in Daylight daylight,
        float stepFraction)
    {
        StepFraction = stepFraction;
        HomePosition = SolarSystemFunctions.GetHomePosition(world, stepFraction);
        var isTooFastToSeeDays = daylight.FractionOfAverage >= 1;
        if (isTooFastToSeeDays)
        {
            return;
        }

        var fractionOfYear = ((world.Get<Climate>().StepCount % Climate.StepsPerYear) + stepFraction) / Climate.StepsPerYear;
        var (sineOfYear, cosineOfYear) = Maths.SinCos(fractionOfYear * MathF.Tau);
        var sunAmongStars = Maths.Atan2(Maths.Cos(Sun.TiltOfThePlanet) * sineOfYear, cosineOfYear);
        var sunOverPlanet = Maths.Atan2(daylight.SunDirection.Z, daylight.SunDirection.X);
        Spin = -sunOverPlanet - sunAmongStars;
    }
}
