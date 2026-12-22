// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Enemy
{
    public float SightDistance;
    public int StepsUntilShooting;
    public int ShotsPerBurst;
    public int StepsBetweenBursts;
    public float AimRadiansPerStep;
    public float PatrolRunShare;
    public int StepsPerTurn;
    public int StepsPerJump;
    public int StepsPatrolled;
    public int StepsInSight;
    public Vector2 PlayerSeenAt;
}
