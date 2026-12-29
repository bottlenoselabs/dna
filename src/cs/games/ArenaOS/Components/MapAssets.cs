// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

[AllowCopy]
internal struct MapAssets
{
    public MapName Name;

    [NotState]
    public AssetBundle Bundle;

    public GpuTexture TileSet;
}
