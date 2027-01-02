// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayer
{
    public int Start;
    public int End;
    public int OuterIndex;
    public int Level;
    public bool IsDrawnDirectly;
    public ShapeBounds Bounds;
    public Vector2 PositionInTexture;

    public readonly bool IsOnImage => Bounds.Maximum.X > 0;
}
