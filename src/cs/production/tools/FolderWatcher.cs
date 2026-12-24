// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Tools;

internal static class FolderWatcher
{
    private static readonly TimeSpan QuietTime = TimeSpan.FromMilliseconds(100);

    public static void Watch(
        IReadOnlyCollection<string> folders,
        IReadOnlyCollection<string> filters,
        Stream? inputToEndWith,
        Action start,
        Action change)
    {
        using var changed = new AutoResetEvent(false);
        using var stopped = new ManualResetEvent(false);
        ConsoleCancelEventHandler stop = (_, arguments) =>
        {
            arguments.Cancel = true;
            _ = stopped.Set();
        };
        Console.CancelKeyPress += stop;

        if (inputToEndWith != null)
        {
            var reader = new Thread(() => WaitForEnd(inputToEndWith, stopped)) { IsBackground = true };
            reader.Start();
        }

        var watchers = new List<FileSystemWatcher>();
        foreach (var folder in folders)
        {
            var watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
            };
            foreach (var filter in filters)
            {
                watcher.Filters.Add(filter);
            }

            watcher.Changed += (_, _) => changed.Set();
            watcher.Created += (_, _) => changed.Set();
            watcher.Deleted += (_, _) => changed.Set();
            watcher.Renamed += (_, _) => changed.Set();
            watcher.Error += (_, arguments) =>
            {
                Console.Error.WriteLine($"Some changes in '{folder}' may have been missed: {arguments.GetException().Message}");
                _ = changed.Set();
            };
            watcher.EnableRaisingEvents = true;
            watchers.Add(watcher);
        }

        start();
        RunChanges(
            stopped,
            changed,
            change);

        foreach (var watcher in watchers)
        {
            watcher.Dispose();
        }

        Console.CancelKeyPress -= stop;
    }

    internal static void RunChanges(
        ManualResetEvent stopped,
        AutoResetEvent changed,
        Action change)
    {
        WaitHandle[] handles = [stopped, changed];
        while (WaitHandle.WaitAny(handles) == 1)
        {
            var isQuiet = false;
            while (!isQuiet)
            {
                isQuiet = !changed.WaitOne(QuietTime);
            }

            change();
        }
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
            Console.WriteLine("The input ended after the watching stopped.");
        }
    }
}
