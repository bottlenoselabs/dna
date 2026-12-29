// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class MapAssetFunctions
{
    public static bool TryLoad(
        MapName name,
        out MapAssets assets,
        out Map map)
    {
        assets = new MapAssets { Name = name };
        var isLoaded = name switch
        {
            MapName.Towers => TryLoad(
                "maps/towers.bundle"u8,
                "maps/towers.bundle/tileset.texture"u8,
                ref assets),
            _ => TryLoad(
                "maps/hills.bundle"u8,
                "maps/hills.bundle/tileset.texture"u8,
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

    public static bool TryReadMap(MapName name, out Map map)
    {
        var path = name == MapName.Towers ? "maps/towers.bundle/towers.map2d"u8 : "maps/hills.bundle/hills.map2d"u8;
        return MapFunctions.TryRead(path, out map);
    }

    public static void Destroy(in MapAssets assets)
    {
        assets.TileSet.Destroy();
        assets.Bundle.Destroy();
    }

    private static bool TryLoad(
        ReadOnlySpan<byte> bundlePath,
        ReadOnlySpan<byte> tileSetPath,
        ref MapAssets assets)
    {
        var bundle = Assets.LoadBundle(bundlePath);
        if (!bundle.TryGetValue(out assets.Bundle))
        {
            Log.Error("The map '{0}' couldn't be loaded: {1}"u8, bundlePath, bundle.Error);
            return false;
        }

        return Images.TryRead(tileSetPath, out assets.TileSet);
    }
}
