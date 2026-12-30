// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class HotReload
{
    private static HotReloadQueue _queue;

    public static int AssetChangeCount { get; private set; }

    public static void PushEvent(in HotReloadEvent reloadEvent)
    {
        if (_queue.IsAlive && !reloadEvent.Path.IsEmpty)
        {
            _queue.Push(reloadEvent);
        }
    }

    internal static bool PollEvent(out HotReloadEvent reloadEvent)
    {
        return _queue.TryTake(out reloadEvent);
    }

    internal static Result Initialize()
    {
        AssetChangeCount = 0;
        Span<byte> directory = stackalloc byte[Files.MaximumPathLength];
        var directoryLength = Assets.ReadCookedAssetsDirectory(directory);
        if (directoryLength <= 0)
        {
            return Result.Success;
        }

        _queue.Create();
        return DirectoryWatcher.Start(directory[..directoryLength]);
    }

    internal static void Poll()
    {
        if (DirectoryWatcher.TakeIsChanged())
        {
            AssetChangeCount++;
        }
    }

    internal static void Shutdown()
    {
        DirectoryWatcher.Stop();
        _queue.Destroy();
    }
}
