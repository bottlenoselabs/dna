// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct SurfaceLink
{
    public int From;
    public int To;
    public float TakeoffX;
    public float BesideLandingX;
    public float LandingX;
    public float LandingHeight;
    public float Rise;
    public float Gap;
    public bool IsJump;
}
