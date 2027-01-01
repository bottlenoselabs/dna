// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct ShapeGradientStopValues
{
    public Vector4 Color;
    public float Position;
    public float ColorShare;
    public int Unused1;
    public int Unused2;
}
