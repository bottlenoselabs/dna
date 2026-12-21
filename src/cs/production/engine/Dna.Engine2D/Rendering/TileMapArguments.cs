// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[StructLayout(LayoutKind.Sequential)]
internal struct TileMapArguments
{
    public GpuSpan<uint> Cells;
    public ulong TileSet;
    public ulong Sampler;
    public Vector2 AcrossTile;
    public Vector2 UpTile;
    public Vector2 BottomLeft;
    public Vector2 CameraPosition;
    public Vector2 WorldToScreen;
    public Vector2 HalfPixelOfTile;
    public uint ColumnCount;
    public uint FirstColumn;
    public uint FirstRow;
    public uint VisibleColumnCount;
    public uint TileSetColumnCount;
    public uint TileSetRowCount;
    public float Depth;
    public uint Padding;
}
