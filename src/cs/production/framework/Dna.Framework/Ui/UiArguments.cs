// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[StructLayout(LayoutKind.Sequential)]
internal struct UiArguments
{
    public Vector2 ScreenSize;
    public Vector2 FontAtlasSize;
    public GpuSpan<UiQuad> Quads;
    public GpuSpan<Vector4> GlyphCells;
    public ulong Font;
    public ulong Icons;
    public ulong AtlasSampler;
    public float ConvertsToLinear;
    public float FontDistanceRange;
    public float IconCellSize;
    public uint IconColumnCount;
    public uint IconRowCount;
    public float IconDistanceRange;
    public float ShadowDeviation;
}
