// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct UiArguments
{
    public Vector2 ScreenSize;
    public GpuSpan<UiQuad> Quads;
    public ulong Sampler;
    public float ConvertsToLinear;
    public float ShadowDeviation;
}
