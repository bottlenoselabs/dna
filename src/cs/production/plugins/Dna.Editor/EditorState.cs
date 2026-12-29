// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Editor;

internal partial struct EditorState : IPluginState
{
    public const int EntitiesWindow = 0;
    public const int MemoryWindow = 1;
    public const int PerformanceWindow = 2;
    public const int DiagnosticsWindow = 3;
    public const int ConsoleWindow = 4;
    public const int AssetsWindow = 5;
    public const int UiSettingsWindow = 6;
    public const int WindowCount = 7;
    public const float LeftDockWidth = 280;
    public const float RightDockWidth = 320;
    public const float BottomDockHeight = 240;

    public StringBounded Text;
    public StringBounded Label;
    public bool IsShown;
    public PluginList Plugins;
    public LineBuffer Requests;
    public bool IsAnswerDue;
    public MemoryBlock AssetList;
    public StringBounded AssetSearch;
    public StringBounded OpenAsset;
    public int FramesUntilAssetRead;
    public int FailedAssetCount;
    public bool IsOnlyFailedAssets;
    public bool HasRawAssets;
    public long ReloadCount;
    public long FirstNewReload;
    public TimeSpan LastReloadTime;
    public ArrayBounded<ConsoleCommand> Commands;
    public ArrayBounded<ConsoleCommand> AskedCommands;
    public StringBounded EnteredCommand;
    public bool IsCommandEntered;
    public StringBounded Command;
    public QueueBoundedInline<ConsoleLine, EditorConsoleLines> ConsoleLines;
    public int RecalledCommand;
    public StringBounded LogSearch;
    public long OpenLogEntry;
    public bool IsShowingErrors;
    public bool IsShowingWarnings;
    public bool IsShowingInfo;
    public Entity EntityToDestroy;
    public bool IsDestroyDialogOpen;
    public EditorDocks Docks;
    public HotReloadTool Assetyard;
    public HotReloadTool WatchCode;
    public bool CanHotReload;
    public bool IsHotReloading;
    public CodeState CodeState;
    public MemoryBlock CodeErrors;
    public int CodeErrorCount;
    public int OpenCodeError;
    public int FramesUntilCodeStateRead;
    public StringBounded SavedLayout;
    public int FramesSinceSave;
    public bool IsLayoutKept;
    public MemoryBlock Allocators;
    public uint SelectedAllocator;
    public QueueBoundedInline<float, EditorMemoryMegabytes> MemoryMegabytes;
    public bool IsEditing;
    public MemoryBlock FrameMilliseconds;
    public bool IsOnlyOverBudget;
    public bool IsHidingShort;
    public StringBounded UiChanges;
    public ArrayBoundedInline<EditorWindow, EditorWindows> Windows;
    public MemoryBlock FirstEntities;
    public MemoryBlock Worlds;
    public int SelectedWorld;
    public int SelectedSystem;
    public int SelectedSingleton;
    public Entity SelectedEntity;
    public StringBounded EntitySearch;
}
