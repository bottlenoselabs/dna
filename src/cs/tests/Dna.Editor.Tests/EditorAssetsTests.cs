// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorAssetsTests : IDisposable
{
    private const int Width = 1600;
    private const int Height = 900;
    private const int FramesUntilRead = 61;

    private static readonly string LayoutPath = Path.Combine(AppContext.BaseDirectory, "Editor.layout");
    private static readonly string CookedAssetsPath = Path.Combine(AppContext.BaseDirectory, "CookedAssets.txt");

    private readonly string _cookedAssets = File.ReadAllText(CookedAssetsPath);
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("editor-assets-tests-");

    private GameClock _clock = new(60);
    private Plugin _editor;

    public void Dispose()
    {
        Log.Clear();
        _editor.Destroy();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        Memory.Shutdown();
        TestMemory.InitializeShared();
        File.WriteAllText(CookedAssetsPath, _cookedAssets);
        File.Delete(LayoutPath);
        _folder.Delete(true);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    [InlineData("A.png")]
    [InlineData("A.png\tA.texture\tmany\t-1\n\t\t\t\t\t\t\t\n")]
    public void GivenAListThatIsNotWhole_WhenTheAssetsAreShown_ThenThereIsNoError(string list)
    {
        StartOrSkip(list);

        Show(FramesUntilRead * 2);

        Assert.Equal(0, Log.GetCount(LogLevel.Error));
    }

    [Theory]
    [InlineData("A.png\tA.texture\t1\t2\t2026-12-22 15:36\tA1B2\n", false)]
    [InlineData("A.png\tA.texture\t1\t2\t2026-12-22 15:36\t\tIt isn't a PNG\n", true)]
    public void GivenAnAsset_WhenTheAssetsAreShown_ThenItHasTheSuccessIconOnlyWithoutAProblem(string list, bool isFailed)
    {
        StartOrSkip(list);

        Show(FramesUntilRead * 2);

        Assert.NotEqual(isFailed, Ui.State.Quads.AsSpan().ToArray().Any(static x => x.Kind == UiQuadKind.Icon && x.Index == (uint)UiIcon.Success));
    }

    [Fact]
    public void GivenAnAssetInTheList_WhenItIsReloadedByAPathWithCapitals_ThenItsRawFileIsFound()
    {
        StartOrSkip("Images/Storm.png\timages/storm.texture\t1\t1\t2026-12-22 15:36\tA1\n");
        Show(1);

        Assets.NoteReload("Images/Storm.texture"u8);

        Assert.True(Assets.TryGetReload(Assets.ReloadCount, out var reload));
        Assert.Equal("Images/Storm.png"u8, EditorPlugin.FindReloadedPath(reload));
    }

    [Fact]
    public void GivenAGameWithoutAList_WhenTheAssetsAreShown_ThenThereIsNoError()
    {
        StartOrSkip(null);

        Show(FramesUntilRead * 2);

        Assert.Equal(0, Log.GetCount(LogLevel.Error));
    }

    [Fact]
    public void GivenALongList_WhenItIsReadAndShownAgain_ThenNoGarbageIsMadeAndNoMemoryIsKept()
    {
        var list = string.Concat(Enumerable.Range(0, 500).Select(i => $"Images/{i}.png\tImages/{i}.texture\t2048\t4096\t2026-12-22 15:36\tA1B2{(i == 0 ? "\tIt isn't a PNG" : string.Empty)}\n"));
        StartOrSkip(list);
        Show(FramesUntilRead);
        var allocatedBytes = Memory.Allocator.AllocatedBytes;
        var before = GC.GetAllocatedBytesForCurrentThread();

        Show(FramesUntilRead * 2);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.Equal(allocatedBytes, Memory.Allocator.AllocatedBytes);
    }

    private void Show(int frameCount)
    {
        for (var i = 0; i < frameCount; i++)
        {
            Ui.BeginFrame(
                Width,
                Height,
                1,
                TimeSpan.FromMilliseconds(16));
            _ = _editor.Show(ref _clock);
        }
    }

    private void StartOrSkip(string? list)
    {
        File.WriteAllText(LayoutPath, "window bottom open 0 0 Assets\n");
        Memory.Shutdown();
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        _editor = Plugin.Load<EditorPlugin>().Value;
        Assert.True(_editor.IsAlive);
        File.WriteAllText(CookedAssetsPath, _folder.FullName + Path.DirectorySeparatorChar);
        if (list != null)
        {
            File.WriteAllText(Path.Combine(_folder.FullName, $".{string.Concat(GpuDevice.Api.ToString().Select(char.ToLowerInvariant))}.assets"), list);
        }

        Log.Clear();
        var show = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = Key.F1
        };
        Assert.True(_editor.HandleEvent(show));
    }
}
