// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static class Maps
{
    public static void Add(World world, in Map map)
    {
        world.Set(map);
        var watch = new MapWatch
        {
            AssetChangeCount = HotReload.AssetChangeCount,
            EditCount = map.EditCount
        };
        world.Set(watch);
    }

    public static bool TakeIsEdited(World world)
    {
        ref var watch = ref world.Get<MapWatch>();
        var editCount = world.Get<Map>().EditCount;
        var isEdited = watch.EditCount != editCount;
        watch.EditCount = editCount;
        return isEdited;
    }

    public static bool Reload(World world)
    {
        ref var watch = ref world.Get<MapWatch>();
        ref var map = ref world.Get<Map>();
        if (watch.AssetChangeCount == HotReload.AssetChangeCount || map.HasUnsavedEdits)
        {
            return false;
        }

        watch.AssetChangeCount = HotReload.AssetChangeCount;
        var result = Map.ReadFromFile(map.Path);
        if (result.IsError)
        {
            Log.Error("The map '{0}' couldn't be read again, so it stays as it was: {1}"u8, map.Path, result.Error);
            return false;
        }

        var cooked = result.Value;
        if (cooked.Hash == map.Hash || RawFile.HasChanged(map.Path, cooked.RawHash))
        {
            cooked.Destroy();
            return false;
        }

        map.Hash = cooked.Hash;
        if (!map.HasSameSize(cooked))
        {
            Log.Error("The map '{0}' has another size or other tiles now, which needs the game to start again."u8, map.Path);
            cooked.Destroy();
            return false;
        }

        var isChanged = !map.HasSameTiles(cooked) || !map.HasSameEntities(cooked);
        cooked.EditCount = map.EditCount;
        cooked.ReloadCount = isChanged ? map.ReloadCount + 1 : map.ReloadCount;
        map.Destroy();
        world.Set(cooked);
        if (isChanged)
        {
            Log.Info("The map '{0}' was reloaded."u8, cooked.Path);
            HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, cooked.Path));
        }

        return isChanged;
    }

    public static void Destroy(World world)
    {
        world.Get<Map>().Destroy();
    }
}
