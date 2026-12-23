// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin : IPlugin
{
    private const int TextCapacity = 2048;
    private const int LabelCapacity = 256;

    private static readonly UiPanelOptions SubsectionOptions = new()
    {
        IsCollapsible = true,
        IsCollapsedAtFirst = true
    };

    private static readonly UiPanelOptions SelectionOptions = new()
    {
        IsPadded = true
    };

    private static readonly UiPanelOptions ComponentOptions = new()
    {
        IsCollapsible = true,
        IsPadded = true
    };

    private static StringFixed _text;
    private static StringFixed _label;
    private static bool _isShown;

    public static ReadOnlySpan<byte> LibraryName => "bottlenoselabs.Dna.Editor"u8;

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

        _text = StringFixed.Create(Memory.Allocator, TextCapacity);
        _label = StringFixed.Create(Memory.Allocator, LabelCapacity);
        _entitySearch = StringFixed.Create(Memory.Allocator, SearchCapacity);
        _logSearch = StringFixed.Create(Memory.Allocator, SearchCapacity);
        _uiChanges = StringFixed.Create(Memory.Allocator, UiChangesCapacity);
        _allocators = Memory.Allocator.Allocate<MemoryAllocatorStatistics>(MaximumAllocatorCount);
        _worlds = Memory.Allocator.Allocate<World>(MaximumWorldCount);
        _firstEntities = Memory.Allocator.Allocate<int>(MaximumWorldCount);
        _frameMilliseconds = Memory.Allocator.Allocate<float>(Profiler.MaximumFrameCount);
        _memoryMegabytes = DequeFixed.Create<float>(Memory.Allocator, Profiler.MaximumFrameCount);
        _layout = StringDynamic.Create(Memory.Allocator);
        _savedLayout = StringDynamic.Create(Memory.Allocator);
        CreateDocks();
        var hasWindows = CreateWindows();
        var hasConsole = CreateConsole();
        var hasAssets = CreateAssets();
        if (!_text.IsAlive || !_label.IsAlive || !_entitySearch.IsAlive || !_logSearch.IsAlive || !_uiChanges.IsAlive || _allocators.IsEmpty || _worlds.IsEmpty || _firstEntities.IsEmpty || _frameMilliseconds.IsEmpty || !_memoryMegabytes.IsAlive || !_docks.IsAlive || !_layout.IsAlive || !_savedLayout.IsAlive || !hasWindows || !hasConsole || !hasAssets)
        {
            Shutdown();
            return new Error(ErrorCode.OutOfMemory, "There's no memory left for the in-game editor."u8);
        }

        _firstEntities.AsSpan<int>().Clear();
        _selectedWorld = 0;
        _selectedSystem = 0;
        _selectedSingleton = 0;
        _selectedEntity = default;
        _entityToDestroy = default;
        _isDestroyDialogOpen = false;
        _selectedAllocator = 0;
        _isOnlyOverBudget = false;
        _isHidingShort = false;
        _isShowingErrors = true;
        _isShowingWarnings = true;
        _isShowingInfo = true;
        LoadLayout();
        InitializeHotReload();
        return Result.Success;
    }

    public static void Shutdown()
    {
        SaveLayout();
        DestroyLayout();
        StopHotReload();
        _text.Destroy();
        _text = default;
        _label.Destroy();
        _label = default;
        _entitySearch.Destroy();
        _entitySearch = default;
        _logSearch.Destroy();
        _logSearch = default;
        _uiChanges.Destroy();
        _uiChanges = default;
        Memory.Allocator.Free(_allocators);
        _allocators = default;
        Memory.Allocator.Free(_worlds);
        _worlds = default;
        Memory.Allocator.Free(_firstEntities);
        _firstEntities = default;
        Memory.Allocator.Free(_frameMilliseconds);
        _frameMilliseconds = default;
        _memoryMegabytes.Destroy();
        _memoryMegabytes = default;
        DestroyWindows();
        DestroyConsole();
        DestroyAssets();
        Hide();
    }

    public static bool HandleEvent(in InputEvent inputEvent)
    {
        if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.F1)
        {
            _isShown = !_isShown;
            _isEditing = false;
            return true;
        }

        return _isShown && HandleModeEvent(inputEvent);
    }

    public static GpuViewport Show(ref GameClock clock)
    {
        if (_memoryMegabytes.IsAlive)
        {
            AddMemoryUsed();
        }

        UpdateHotReload();

        ListWindows();
        SaveLayoutNowAndThen();
        if (!_isShown || !_text.IsAlive)
        {
            return Ui.FreeArea;
        }

        ShowMenuBar(ref clock);
        if (!_isShown)
        {
            return Ui.FreeArea;
        }

        ShowToolbar(ref clock);
        RunCommands(ref clock);
        ShowDestroyDialog();
        ReadAssetsNowAndThen();
        ShowDocks();
        ShowMode();
        ShowWindows();
        return Ui.FreeArea;
    }
}
