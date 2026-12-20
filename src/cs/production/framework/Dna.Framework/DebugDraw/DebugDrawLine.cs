// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct DebugDrawLine
{
    public Vector3 Start;
    public float StartPadding;
    public Vector3 End;
    public float EndPadding;
    public Vector4 Color;
}