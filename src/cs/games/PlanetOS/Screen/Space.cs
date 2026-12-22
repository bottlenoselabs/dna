// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[StructLayout(LayoutKind.Sequential)]
internal struct Space
{
    public Matrix4x4 SpaceToScreen;
    public Vector4 SunPosition;
    public Vector4 CameraPosition;
    public GpuSpan<SpaceBody> Bodies;
    public GpuSpan<Vector4> Orbits;
    public float OrbitOpacity;
}
