// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct HotReload
{
    public const int MaximumEventCount = 8;
    public const int MaximumAssetBytes = 128;
    public const int MaximumErrorBytes = 256;
    public const int SlotBytes = MaximumAssetBytes + MaximumErrorBytes;
    public const long FlashTicks = TimeSpan.TicksPerSecond * 5;
    public const long PollTicks = TimeSpan.TicksPerSecond / 2;

    private const int MaximumPathBytes = 4 * 1024;
    private const int MaximumCodeErrorBytes = 16 * 1024;
    private const int MaximumLabelBytes = 256;
    private const int OutputCapacity = 4 * 1024;

    public HotReloadTool Assetyard;
    public HotReloadTool WatchCode;
    public StringBounded OutputFolder;
    public StringBounded AssetListPath;
    public StringBounded CodeErrors;
    public StringBounded AssetListText;
    public MemoryBlock EventText;
    public StringBounded Label;
    public LineBuffer AssetyardOutput;
    public ArrayBounded<HotReloadEvent> Events;
    public RunLog ToolLog;
    public LocalTime LastSuccessTime;
    public LocalTime BuildStartTime;
    public LocalTime NextPollTime;
    public HotReloadCodeState CodeState;
    public int CodeErrorCount;
    public int FailedAssetCount;
    public int NextEventSlot;
    public bool IsEnabled;
    public bool IsActive;
    public bool HasSuccessFlash;
    public bool HasBuildStartTime;

    public readonly bool IsAlive =>
        OutputFolder.IsAlive
        && AssetListPath.IsAlive
        && CodeErrors.IsAlive
        && AssetListText.IsAlive
        && !EventText.IsEmpty
        && Label.IsAlive
        && AssetyardOutput.IsAlive
        && Events.IsAlive
        && ToolLog.Lines.IsAlive;

    public readonly bool CanHotReload => Assetyard.CanStart || WatchCode.CanStart;

    public readonly bool IsRunning => Assetyard.Program.IsAlive || WatchCode.Program.IsAlive;

    public readonly bool IsUsingAssetyard => Assetyard.IsBuilding;

    public readonly bool IsWorking => IsEnabled && (Assetyard.IsBuilding || WatchCode.IsBuilding || CodeState == HotReloadCodeState.Building);

    public static HotReload Create()
    {
        return new HotReload
        {
            OutputFolder = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            AssetListPath = StringBounded.Create(Memory.Allocator, MaximumPathBytes),
            CodeErrors = StringBounded.Create(Memory.Allocator, MaximumCodeErrorBytes),
            AssetListText = StringBounded.Create(Memory.Allocator, MaximumCodeErrorBytes),
            EventText = Memory.Allocator.Allocate(MaximumEventCount * SlotBytes),
            Label = StringBounded.Create(Memory.Allocator, MaximumLabelBytes),
            AssetyardOutput = LineBuffer.Create(OutputCapacity),
            Events = ArrayBounded.Create<HotReloadEvent>(Memory.Allocator, MaximumEventCount),
            ToolLog = RunLog.Create(),
            IsEnabled = true
        };
    }

    public void Destroy()
    {
        Assetyard.Program.Destroy();
        WatchCode.Program.Destroy();
        ToolLog.Destroy();
        Events.Destroy();
        AssetyardOutput.Destroy();
        Label.Destroy();
        Memory.Allocator.Free(EventText);
        AssetListText.Destroy();
        CodeErrors.Destroy();
        AssetListPath.Destroy();
        OutputFolder.Destroy();
        this = default;
    }
}
