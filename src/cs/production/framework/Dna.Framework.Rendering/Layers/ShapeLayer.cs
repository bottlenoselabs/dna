// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapeLayer
{
    public const int ClipLevel = int.MaxValue;

    public int Start;
    public int End;
    public int OuterIndex;
    public int Level;
    public int OuterLeftOutCount;
    public int ClipIndex;
    public bool IsDrawnDirectly;
    public bool IsLeftOut;
    public float Deviation;
    public float PixelsPerTexel;
    public float MarginPixels;
    public ShapeBounds Bounds;
    public Vector2 PositionInTexture;
    public Vector2 PositionInBlurred;

    public readonly bool IsClip => Level == ClipLevel;

    public readonly bool IsBlurred => Deviation > 0;

    public readonly bool IsOnImage => Bounds.Maximum.X > Bounds.Minimum.X;
}
