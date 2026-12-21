// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    public static int AssetsCookedCount { get; private set; }

    internal static void StartWatchingAssets()
    {
        AssetsCookedCount = 0;
        Span<byte> folder = stackalloc byte[MaximumPathLength];
        var folderLength = ReadCookedAssetsFolder(folder);
        if (folderLength <= 0)
        {
            return;
        }

        var started = FolderWatcher.Start(folder[..folderLength]);
        if (started.IsError)
        {
            Log.Warning("Assets won't be reloaded when they're cooked again: {0}"u8, started.Error);
        }
    }

    internal static void PollAssets()
    {
        if (FolderWatcher.TakeIsChanged())
        {
            AssetsCookedCount++;
        }
    }

    internal static void StopWatchingAssets()
    {
        FolderWatcher.Stop();
    }
}
