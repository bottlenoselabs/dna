// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct DebugDrawArguments
{
    public GpuSpan<DebugDrawLine> Lines;
    public GpuSpan<DebugDrawTriangle> Triangles;
    public Vector4 WorldToClipRow1;
    public Vector4 WorldToClipRow2;
    public Vector4 WorldToClipRow3;
    public Vector4 WorldToClipRow4;
    public Vector2 PictureSize;
    public float LineWidth;
    public float ConvertsToLinear;
}