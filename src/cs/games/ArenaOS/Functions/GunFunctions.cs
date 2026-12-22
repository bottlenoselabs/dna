// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class GunFunctions
{
    private const int StepsBetweenShots = 6;
    private const int Damage = 1;
    private const float BulletUnitsPerSecond = 1100;

    public static Gun CreateRifle()
    {
        return new Gun
        {
            StepsBetweenShots = StepsBetweenShots,
            Damage = Damage,
            BulletUnitsPerSecond = BulletUnitsPerSecond
        };
    }
}
