// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeClipArea
{
    public ShapePlaneAxes Axes;
    public Vector4 CornerRadii;
    public Vector2 HalfSize;
    public int OuterIndex;
    public float EdgePixels;
    public int LayerIndex;
    public bool IsInverted;
    public bool NeedsDrawnClip;
}
