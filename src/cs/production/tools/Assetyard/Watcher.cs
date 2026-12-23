// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Assetyard;

internal static class Watcher
{
    private static readonly TimeSpan QuietTime = TimeSpan.FromMilliseconds(100);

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

        using var changed = new AutoResetEvent(false);
        using var stopped = new ManualResetEvent(false);
        Console.CancelKeyPress += (_, arguments) =>
        {
            arguments.Cancel = true;
            _ = stopped.Set();
        };

        if (inputToEndWith != null)
        {
            var reader = new Thread(() => WaitForEnd(inputToEndWith, stopped)) { IsBackground = true };
            reader.Start();
        }

        var watchers = new List<FileSystemWatcher>();
        foreach (var folder in rawFolders)
        {
            var watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
            };
            watcher.Changed += (_, _) => changed.Set();
            watcher.Created += (_, _) => changed.Set();
            watcher.Deleted += (_, _) => changed.Set();
            watcher.Renamed += (_, _) => changed.Set();
            watcher.EnableRaisingEvents = true;
            watchers.Add(watcher);
        }

        _ = Cooker.Cook(rawFolders, options);
        Console.WriteLine($"assetyard: Watching {rawFolders.Count} Assets/Raw {(rawFolders.Count == 1 ? "folder" : "folders")} in {options.Folder} for {options.GpuApi}.{(inputToEndWith == null ? " Press Ctrl+C to stop." : string.Empty)}");
        WaitHandle[] handles = [stopped, changed];
        while (WaitHandle.WaitAny(handles) == 1)
        {
            var isQuiet = false;
            while (!isQuiet)
            {
                isQuiet = !changed.WaitOne(QuietTime);
            }

            _ = Cooker.Cook(rawFolders, options);
        }

        foreach (var watcher in watchers)
        {
            watcher.Dispose();
        }

        Console.WriteLine("assetyard: Stopped watching.");
        return CommandLine.Success;
    }

    private static void WaitForEnd(Stream input, ManualResetEvent stopped)
    {
        var buffer = new byte[256];
        while (input.Read(buffer) > 0)
        {
        }

        try
        {
            _ = stopped.Set();
        }
        catch (ObjectDisposedException)
        {
            Console.WriteLine("assetyard: The input ended after Assetyard stopped.");
        }
    }
}
