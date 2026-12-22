// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[StructLayout(LayoutKind.Sequential)]
internal struct SpriteArguments
{
    public GpuSpan<SpriteInstance> Sprites;
    public GpuSpan<uint> Order;
    public Vector2 CameraPosition;
    public Vector2 WorldToScreen;
    public ulong Sampler;
    public ulong WorldDepth;
}
