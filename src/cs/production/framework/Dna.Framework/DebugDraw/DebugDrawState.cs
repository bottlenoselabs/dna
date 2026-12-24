// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct DebugDrawState
{
    public GpuHeap Heap;
    public GpuRenderPipeline LinePipeline;
    public GpuRenderPipeline TrianglePipeline;
    public ArrayBounded<DebugDrawLine> Lines;
    public ArrayBounded<DebugDrawTriangle> Triangles;
    public long DrawCount;
    public bool ConvertsToLinear;
    public bool IsFullLogged;
}