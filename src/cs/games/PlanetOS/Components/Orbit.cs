// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Orbit
{
    public float Radius;
    public float FirstAngle;
    public int StepsPerTurn;

    public readonly Vector3 GetFromCenter(long step)
    {
        var fractionOfTurn = (float)(step % StepsPerTurn) / StepsPerTurn;
        var (sine, cosine) = Maths.SinCos(FirstAngle + (fractionOfTurn * MathF.Tau));
        return new Vector3(cosine, 0, -sine) * Radius;
    }
}
