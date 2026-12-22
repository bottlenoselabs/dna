// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[StructLayout(LayoutKind.Sequential)]
internal struct SpaceBody
{
    public Vector4 PositionAndRadius;
    public Vector4 ColorAndKind;
    public Vector4 SecondColorAndPattern;
}
