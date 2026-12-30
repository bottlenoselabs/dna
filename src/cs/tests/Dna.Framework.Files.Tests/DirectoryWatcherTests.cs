// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(DirectoryWatcher))]
public sealed class DirectoryWatcherTests : IDisposable
{
    private const int MaximumChangeCount = 25;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "dna-folder-changes-" + Guid.NewGuid().ToString("N"));

    public DirectoryWatcherTests()
    {
        _ = Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        DirectoryWatcher.Stop();
        Directory.Delete(_directory, true);
    }

    [Fact]
    public void GivenAWatchedDirectory_WhenAFileIsMovedIntoIt_ThenItIsAChange()
    {
        var started = DirectoryWatcher.Start(Encoding.UTF8.GetBytes(_directory));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));
        Assert.False(DirectoryWatcher.TakeIsChanged());

        File.WriteAllText(Path.Combine(_directory, ".assets.writing"), "1");
        File.Move(Path.Combine(_directory, ".assets.writing"), Path.Combine(_directory, ".assets"), true);

        Assert.True(WaitForChange());
        var changeCount = 1;
        while (changeCount < MaximumChangeCount && WaitForChange(TimeSpan.FromMilliseconds(200)))
        {
            changeCount++;
        }

        Assert.False(DirectoryWatcher.TakeIsChanged());
    }

    [Fact]
    public void GivenAWatchedDirectory_WhenNothingChanges_ThenThereIsNoChange()
    {
        var started = DirectoryWatcher.Start(Encoding.UTF8.GetBytes(_directory));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));

        Assert.False(WaitForChange(TimeSpan.FromMilliseconds(200)));
    }

    [Fact]
    public void GivenADirectoryThatIsNotThere_WhenItIsWatched_ThenItIsAnError()
    {
        var started = DirectoryWatcher.Start(Encoding.UTF8.GetBytes(Path.Combine(_directory, "missing")));

        Assert.True(started.IsError);
        Assert.False(DirectoryWatcher.IsStarted);
    }

    [Fact]
    public void GivenAWatchedDirectory_WhenTheWatcherIsStopped_ThenItIsNotStarted()
    {
        var started = DirectoryWatcher.Start(Encoding.UTF8.GetBytes(_directory));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));

        DirectoryWatcher.Stop();

        Assert.False(DirectoryWatcher.IsStarted);
        Assert.False(DirectoryWatcher.TakeIsChanged());
    }

    internal static bool WaitForChange(TimeSpan? timeout = null)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < (timeout ?? TimeSpan.FromSeconds(5)))
        {
            if (DirectoryWatcher.TakeIsChanged())
            {
                return true;
            }

            Thread.Sleep(10);
        }

        return false;
    }
}
