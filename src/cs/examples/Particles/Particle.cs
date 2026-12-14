// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Particles;

[StructLayout(LayoutKind.Sequential)]
internal struct Particle
{
    public Vector2 OffsetFromCenter;
    public Vector2 Position;
    public Vector2 Velocity;
}
