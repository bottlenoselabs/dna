// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Gun
{
    public int StepsBetweenShots;
    public int StepsUntilNextShot;
    public int Damage;
    public float BulletUnitsPerSecond;
}
