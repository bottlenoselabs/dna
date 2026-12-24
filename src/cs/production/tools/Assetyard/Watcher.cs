// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Tools;

namespace bottlenoselabs.Assetyard;

internal static class Watcher
{
    public static int Watch(CookOptions options, Stream? inputToEndWith)
    {
        if (!Directory.Exists(options.Folder))
        {
            Console.Error.WriteLine($"assetyard: The folder '{options.Folder}' isn't there.");
            return CommandLine.Failure;
        }

        var rawFolders = Cooker.FindRawFolders(options.Folder);
        if (rawFolders.Count == 0)
        {
            Console.Error.WriteLine($"assetyard: There's no Assets/Raw folder in '{options.Folder}' to watch.");
            return CommandLine.Failure;
        }

        FolderWatcher.Watch(
            rawFolders,
            [],
            inputToEndWith,
            () =>
            {
                _ = Cooker.Cook(rawFolders, options);
                Console.WriteLine($"assetyard: Watching {rawFolders.Count} Assets/Raw {(rawFolders.Count == 1 ? "folder" : "folders")} in {options.Folder} for {options.GpuApi}.{(inputToEndWith == null ? " Press Ctrl+C to stop." : string.Empty)}");
            },
            () => _ = Cooker.Cook(rawFolders, options));
        Console.WriteLine("assetyard: Stopped watching.");
        return CommandLine.Success;
    }
}
