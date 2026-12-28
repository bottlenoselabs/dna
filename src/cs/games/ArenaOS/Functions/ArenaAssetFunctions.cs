// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class ArenaAssetFunctions
{
    public static bool TryLoad(
        ArenaName name,
        out ArenaAssets assets,
        out Map map)
    {
        assets = new ArenaAssets { Name = name };
        var isLoaded = name switch
        {
            ArenaName.Towers => TryLoad(
                "arenas/towers.bundle"u8,
                "arenas/towers.bundle/tileset.texture"u8,
                ref assets),
            _ => TryLoad(
                "arenas/hills.bundle"u8,
                "arenas/hills.bundle/tileset.texture"u8,
                ref assets)
        };
        map = default;
        isLoaded = isLoaded && TryReadMap(name, out map);
        if (!isLoaded)
        {
            Destroy(assets);
        }

        return isLoaded;
    }

    public static bool TryReadMap(ArenaName name, out Map map)
    {
        var path = name == ArenaName.Towers ? "arenas/towers.bundle/arena.map2d"u8 : "arenas/hills.bundle/arena.map2d"u8;
        return MapFunctions.TryRead(path, out map);
    }

    public static void Destroy(in ArenaAssets assets)
    {
        assets.TileSet.Destroy();
        assets.Bundle.Destroy();
    }

    private static bool TryLoad(
        ReadOnlySpan<byte> bundlePath,
        ReadOnlySpan<byte> tileSetPath,
        ref ArenaAssets assets)
    {
        var bundle = Assets.LoadBundle(bundlePath);
        if (!bundle.TryGetValue(out assets.Bundle))
        {
            Log.Error("The arena '{0}' couldn't be loaded: {1}"u8, bundlePath, bundle.Error);
            return false;
        }

        return Images.TryRead(tileSetPath, out assets.TileSet);
    }
}
