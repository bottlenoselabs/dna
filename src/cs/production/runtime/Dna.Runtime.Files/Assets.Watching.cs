// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

public static partial class Assets
{
    public static int CookedCount { get; private set; }

    internal static void StartWatching()
    {
        CookedCount = 0;
        Span<byte> directory = stackalloc byte[Files.MaximumPathLength];
        var directoryLength = Files.ReadCookedAssetsDirectory(directory);
        if (directoryLength <= 0)
        {
            return;
        }

        var started = DirectoryWatcher.Start(directory[..directoryLength]);
        if (started.IsError)
        {
            Log.Warning("Assets won't be reloaded when they're cooked again: {0}"u8, started.Error);
        }
    }

    internal static void PollCooked()
    {
        if (DirectoryWatcher.TakeIsChanged())
        {
            CookedCount++;
        }
    }

    internal static void StopWatching()
    {
        DirectoryWatcher.Stop();
    }
}
