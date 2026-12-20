// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public readonly struct TileMapOptions
{
    public int ColumnCount { get; init; }

    public int RowCount { get; init; }

    public Vector2 TileSize { get; init; }

    public GpuTexture TileSet { get; init; }

    public int TileSetColumnCount { get; init; }

    public int TileSetRowCount { get; init; }
}
