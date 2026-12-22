// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Chase
{
    public float StopDistance;
    public int StepsUntilGivingUp;
    public ChaseGoal Goal;
    public int StepsLeft;
    public int Surface;
    public int TargetSurface;
    public int Link;
}
