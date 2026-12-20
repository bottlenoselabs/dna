// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct DebugDrawTriangle
{
    public Vector3 First;
    public float FirstPadding;
    public Vector3 Second;
    public float SecondPadding;
    public Vector3 Third;
    public float ThirdPadding;
    public Vector4 Color;
}