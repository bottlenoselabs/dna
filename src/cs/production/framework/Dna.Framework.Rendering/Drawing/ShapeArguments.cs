// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct ShapeArguments
{
    public GpuSpan<Shape> Shapes;
    public GpuSpan<Shape> Dashes;
    public GpuSpan<ShapePlaneAxes> Planes;
    public GpuSpan<ShapeClipValues> Clips;
    public GpuSpan<ShapeGradientValues> Gradients;
    public GpuSpan<ShapeGradientStopValues> GradientStops;
    public Vector4 WorldToClipRow1;
    public Vector4 WorldToClipRow2;
    public Vector4 WorldToClipRow3;
    public Vector4 WorldToClipRow4;
    public Vector4 LayerToImage;
    public ulong Sampler;
    public ulong ClipTexture;
    public Vector2 ImageSize;
    public float ConvertsToLinear;
    public int FirstShape;
}
