// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct ShapeBlurArguments
{
    public ulong Source;
    public ulong Sampler;
    public Vector2 SourceTextureSize;
    public Vector2 SourceMinimum;
    public Vector2 SourceSize;
    public Vector2 TargetSize;
    public Vector2 Direction;
    public float PixelsPerTexel;
    public float Deviation;
}
