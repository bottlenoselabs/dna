// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Tools;

namespace bottlenoselabs.WatchCode.Tests;

public sealed class FolderWatcherTests : IDisposable
{
    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("watchcode-tests-");
    private readonly BlockingInput _input = new();
    private readonly SemaphoreSlim _changes = new(0);

    public void Dispose()
    {
        _input.Dispose();
        _changes.Dispose();
        _folder.Delete(true);
    }

    [Fact]
    public async Task GivenTwoWatchedFolders_WhenAFileIsSavedInEach_ThenEachSaveIsNoticed()
    {
        var watching = await StartAsync(() => _changes.Release());

        Save("Game/Systems/A.cs");
        Assert.True(await _changes.WaitAsync(MostTime, TestContext.Current.CancellationToken));
        while (await _changes.WaitAsync(TimeSpan.Zero, TestContext.Current.CancellationToken))
        {
        }

        Save("Engine/B.cs");

        Assert.True(await _changes.WaitAsync(MostTime, TestContext.Current.CancellationToken));
        _input.End();
        await watching.WaitAsync(MostTime, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task WhenAFileIsSavedDuringAChange_ThenItIsNoticedAfterTheChange()
    {
        using var stopped = new ManualResetEvent(false);
        using var changed = new AutoResetEvent(true);
        var count = 0;
        var watching = Task.Run(() => FolderWatcher.RunChanges(
            stopped,
            changed,
            () =>
            {
                count++;
                _ = count == 1 ? changed.Set() : stopped.Set();
            }), TestContext.Current.CancellationToken);

        var first = await Task.WhenAny(watching, Task.Delay(MostTime, TestContext.Current.CancellationToken));
        _ = stopped.Set();

        Assert.Same(watching, first);
        Assert.Equal(2, count);
    }

    [Fact]
    public void GivenAnInputWithBytesInIt_WhenAFolderIsWatched_ThenItStopsOnlyWhenAllOfTheInputIsRead()
    {
        using var input = new MemoryStream(new byte[1000]);

        FolderWatcher.Watch(
            [_folder.FullName],
            ["*.cs"],
            input,
            static () => { },
            static () => { });

        Assert.Equal(1000, input.Position);
    }

    private async Task<Task> StartAsync(Action change)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var game = _folder.CreateSubdirectory("Game");
        _ = game.CreateSubdirectory("Systems");
        var engine = _folder.CreateSubdirectory("Engine");
        var watching = Task.Run(() => FolderWatcher.Watch(
            [game.FullName, engine.FullName],
            ["*.cs"],
            _input,
            started.SetResult,
            change));
        await started.Task.WaitAsync(MostTime, TestContext.Current.CancellationToken);
        return watching;
    }

    private void Save(string path)
    {
        File.WriteAllText(Path.Combine(_folder.FullName, path), "code");
    }
}
