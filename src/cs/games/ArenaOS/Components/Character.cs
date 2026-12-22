// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Character
{
    public Entity GunArm;
    public Vector2 AimDirection;
    public Vector2 StartPosition;
    public float PushUnitsPerSecond;
    public float RunUnitsPerSecond;
    public float JumpUnitsPerSecond;
    public int FullHealth;
    public int Health;
    public int StepsUntilBack;
    public Vector2 Across;
    public Vector2 GroundNormal;

    public readonly bool IsOnGround => GroundNormal != Vector2.Zero;
}
