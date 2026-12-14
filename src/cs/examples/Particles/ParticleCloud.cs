// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Particles;

[StructLayout(LayoutKind.Sequential)]
internal struct ParticleCloud
{
    public ulong Particles;
    public uint ParticleCount;
    public float ParticleSize;
    public Vector2 Center;
    public Vector2 ScreenSize;
    public float DiscAngle;
    public float StepSeconds;
    public float StepFraction;
}
