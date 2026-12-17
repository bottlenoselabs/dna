// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(FolderChanges))]
public sealed class FolderChangesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-folder-changes-" + Guid.NewGuid().ToString("N"));

    public FolderChangesTests()
    {
        _ = Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        FolderChanges.Stop();
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void AFileMovedIntoTheFolderIsAChange()
    {
        var started = FolderChanges.Start(Encoding.UTF8.GetBytes(_folder));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));
        Assert.False(FolderChanges.TakeIsChanged());

        System.IO.File.WriteAllText(Path.Combine(_folder, ".cooked.writing"), "1");
        System.IO.File.Move(Path.Combine(_folder, ".cooked.writing"), Path.Combine(_folder, ".cooked"), true);

        Assert.True(WaitForChange());
        Assert.False(FolderChanges.TakeIsChanged());
    }

    [Fact]
    public void NothingChangedIsNoChange()
    {
        var started = FolderChanges.Start(Encoding.UTF8.GetBytes(_folder));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));

        Assert.False(WaitForChange(TimeSpan.FromMilliseconds(200)));
    }

    [Fact]
    public void AFolderThatIsntThereCantBeWatched()
    {
        var started = FolderChanges.Start(Encoding.UTF8.GetBytes(Path.Combine(_folder, "missing")));

        Assert.True(started.IsError);
        Assert.False(FolderChanges.IsStarted);
    }

    [Fact]
    public void StoppingWakesTheWatcher()
    {
        var started = FolderChanges.Start(Encoding.UTF8.GetBytes(_folder));
        Assert.False(started.IsError, Utf8Strings.ToString(started.Error));

        FolderChanges.Stop();

        Assert.False(FolderChanges.IsStarted);
        Assert.False(FolderChanges.TakeIsChanged());
    }

    internal static bool WaitForChange(TimeSpan? timeout = null)
    {
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start) < (timeout ?? TimeSpan.FromSeconds(5)))
        {
            if (FolderChanges.TakeIsChanged())
            {
                return true;
            }

            System.Threading.Thread.Sleep(10);
        }

        return false;
    }
}
