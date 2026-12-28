// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Round
{
    private const int StepsUntilResultIsShown = 60;
    private const int StepsUntilPlayingAgain = 90;

    public RoundResult Result;
    public int StepCount;
    public int StepsSinceEnd;
    public int EnemyCount;
    public bool HadEnemies;
    public bool IsStarting;
    public bool IsEditing;

    public readonly bool IsResultShown => Result != RoundResult.None && StepsSinceEnd >= StepsUntilResultIsShown;

    public readonly bool CanPlayAgain => StepsSinceEnd >= StepsUntilPlayingAgain;
}
