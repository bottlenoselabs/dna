// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GpuCommandPoolState
{
    public nint Allocator;
    public nint CommandBuffer;
    public nint ArgumentTable;
    public nint Encoder;
    public bool IsDrawingToTexture;
    public bool HasDepth;
    public float ClearDepth;
}
