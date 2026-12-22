// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(FolderWatcher))]
public sealed class FolderWatcherTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-folder-changes-" + Guid.NewGuid().ToString("N"));

    public FolderWatcherTests()
    {
        _ = Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        FolderWatcher.Stop();
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void AFileMovedIntoTheFolderIsAChange()
    {
        var started = FolderWatcher.Start(Encoding.UTF8.GetBytes(_folder));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));
        Assert.False(FolderWatcher.TakeIsChanged());

        System.IO.File.WriteAllText(Path.Combine(_folder, ".assets.writing"), "1");
        System.IO.File.Move(Path.Combine(_folder, ".assets.writing"), Path.Combine(_folder, ".assets"), true);

        Assert.True(WaitForChange());
        while (WaitForChange(TimeSpan.FromMilliseconds(200)))
        {
        }

        Assert.False(FolderWatcher.TakeIsChanged());
    }

    [Fact]
    public void NothingChangedIsNoChange()
    {
        var started = FolderWatcher.Start(Encoding.UTF8.GetBytes(_folder));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));

        Assert.False(WaitForChange(TimeSpan.FromMilliseconds(200)));
    }

    [Fact]
    public void AFolderThatIsntThereCantBeWatched()
    {
        var started = FolderWatcher.Start(Encoding.UTF8.GetBytes(Path.Combine(_folder, "missing")));

        Assert.True(started.IsError);
        Assert.False(FolderWatcher.IsStarted);
    }

    [Fact]
    public void StoppingWakesTheWatcher()
    {
        var started = FolderWatcher.Start(Encoding.UTF8.GetBytes(_folder));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));

        FolderWatcher.Stop();

        Assert.False(FolderWatcher.IsStarted);
        Assert.False(FolderWatcher.TakeIsChanged());
    }

    internal static bool WaitForChange(TimeSpan? timeout = null)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < (timeout ?? TimeSpan.FromSeconds(5)))
        {
            if (FolderWatcher.TakeIsChanged())
            {
                return true;
            }

            System.Threading.Thread.Sleep(10);
        }

        return false;
    }
}
