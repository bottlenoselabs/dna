// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin : IPlugin
{
    private const int TextCapacity = 2048;
    private const int LabelCapacity = 256;

    private static readonly EditorUiPanelOptions SubsectionOptions = new()
    {
        IsCollapsible = true,
        IsCollapsedAtFirst = true
    };

    private static readonly EditorUiPanelOptions SelectionOptions = new()
    {
        IsPadded = true
    };

    private static readonly EditorUiPanelOptions ComponentOptions = new()
    {
        IsCollapsible = true,
        IsPadded = true
    };

    public static PluginStateType StateType => PluginStateType.Create<EditorState>();

    private static ReadOnlySpan<byte> LibraryName => "bottlenoselabs.Dna.Editor"u8;

    private static ref EditorState State => ref Plugin.GetState<EditorState>();

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<EditorPlugin>();
    }

    public static Result Initialize()
    {
        if (!Memory.IsInitialized)
        {
            return new Error(ErrorCode.NotInitialized, "Initialize the memory before the in-game editor."u8);
        }

        State.Text = StringFixed.Create(Memory.Allocator, TextCapacity);
        State.Label = StringFixed.Create(Memory.Allocator, LabelCapacity);
        State.EntitySearch = StringFixed.Create(Memory.Allocator, SearchCapacity);
        State.LogSearch = StringFixed.Create(Memory.Allocator, SearchCapacity);
        State.UiChanges = StringFixed.Create(Memory.Allocator, UiChangesCapacity);
        State.Allocators = Memory.Allocator.Allocate<MemoryAllocatorStatistics>(MaximumAllocatorCount);
        State.Worlds = Memory.Allocator.Allocate<World>(MaximumWorldCount);
        State.FirstEntities = Memory.Allocator.Allocate<int>(MaximumWorldCount);
        State.FrameMilliseconds = Memory.Allocator.Allocate<float>(Profiler.MaximumFrameCount);
        State.MemoryMegabytes = DequeFixed.Create<float>(Memory.Allocator, Profiler.MaximumFrameCount);
        State.Layout = StringDynamic.Create(Memory.Allocator);
        State.SavedLayout = StringDynamic.Create(Memory.Allocator);
        CreateDocks();
        CreateWindows();
        var hasConsole = CreateConsole();
        var hasAssets = CreateAssets();
        if (!State.Text.IsAlive || !State.Label.IsAlive || !State.EntitySearch.IsAlive || !State.LogSearch.IsAlive || !State.UiChanges.IsAlive || State.Allocators.IsEmpty || State.Worlds.IsEmpty || State.FirstEntities.IsEmpty || State.FrameMilliseconds.IsEmpty || !State.MemoryMegabytes.IsAlive || !State.Layout.IsAlive || !State.SavedLayout.IsAlive || !hasConsole || !hasAssets)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the in-game editor."u8);
        }

        State.FirstEntities.AsSpan<int>().Clear();
        State.SelectedWorld = 0;
        State.SelectedSystem = 0;
        State.SelectedSingleton = 0;
        State.SelectedEntity = default;
        State.EntityToDestroy = default;
        State.IsDestroyDialogOpen = false;
        State.SelectedAllocator = 0;
        State.IsOnlyOverBudget = false;
        State.IsHidingShort = false;
        State.IsShowingErrors = true;
        State.IsShowingWarnings = true;
        State.IsShowingInfo = true;
        var plugins = PluginList.Load(LibraryName);
        if (plugins.IsError)
        {
            Shutdown();
            return plugins.Error;
        }

        State.Plugins = plugins.Value;
        LoadLayout();
        InitializeHotReload();
        InitializeReloads();
        return Result.Success;
    }

    public static void Shutdown()
    {
        State.Plugins.Destroy();
        SaveLayout();
        DestroyLayout();
        StopHotReload();
        State.Text.Destroy();
        State.Text = default;
        State.Label.Destroy();
        State.Label = default;
        State.EntitySearch.Destroy();
        State.EntitySearch = default;
        State.LogSearch.Destroy();
        State.LogSearch = default;
        State.UiChanges.Destroy();
        State.UiChanges = default;
        Memory.Allocator.Free(State.Allocators);
        State.Allocators = default;
        Memory.Allocator.Free(State.Worlds);
        State.Worlds = default;
        Memory.Allocator.Free(State.FirstEntities);
        State.FirstEntities = default;
        Memory.Allocator.Free(State.FrameMilliseconds);
        State.FrameMilliseconds = default;
        State.MemoryMegabytes.Destroy();
        State.MemoryMegabytes = default;
        DestroyWindows();
        DestroyConsole();
        DestroyAssets();
        ForgetCodeState();
        EditorUi.Shutdown();
        Hide();
    }

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)
    {
        if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.F1)
        {
            State.IsShown = !State.IsShown;
            State.IsEditing = false;
            return true;
        }

        return State.IsShown && (HandleModeEvent(inputEvent) || HandlePluginsEvent(inputEvent, isUsed));
    }

    public static GpuViewport Show(
        Plugin plugin,
        Plugin host,
        ref GameClock clock)
    {
        ShowEditor(ref clock);
        return State.Plugins.Show(plugin, ref clock);
    }

    private static void ShowEditor(ref GameClock clock)
    {
        if (!EditorUi.IsInitialized && EditorUi.Initialize().IsError)
        {
            return;
        }

        EditorUi.BeginFrame();
        if (State.MemoryMegabytes.IsAlive)
        {
            AddMemoryUsed();
        }

        UpdateHotReload();
        NoticeReloads();
        ListWindows();
        SaveLayoutNowAndThen();
        if (!State.IsShown || !State.Text.IsAlive)
        {
            return;
        }

        ForgetDestroyedEntities();
        ShowMenuBar(ref clock);
        if (!State.IsShown)
        {
            return;
        }

        ReadCodeStateNowAndThen();
        ReadAssetsNowAndThen();
        ShowToolbar(ref clock);
        ShowStatusBar();
        RunCommands(ref clock);
        ShowDestroyDialog();
        ShowDocks();
        ShowMode();
        ShowWindows();
    }
}
