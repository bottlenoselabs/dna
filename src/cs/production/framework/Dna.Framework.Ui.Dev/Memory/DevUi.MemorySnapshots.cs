// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const int SnapshotVersion = 1;
    private const int SnapshotPathCapacity = 64;
    private const int SnapshotBytesAtOnce = 4096;
    private const int LongestSnapshotLineBytes = 2048;

    internal static bool IsStartedByStudio
    {
        get => State.MemorySnapshots.IsStartedByStudio;
        set => State.MemorySnapshots.IsStartedByStudio = value;
    }

    private static bool CanTakeSnapshots => Checks.IsEnabled && !TargetPlatform.IsBrowser;

    internal static bool TryGetUntoldSnapshot(StringBounded path)
    {
        ref readonly var snapshots = ref State.MemorySnapshots;
        if (snapshots.ToldCount == snapshots.SavedCount)
        {
            return false;
        }

        WriteSnapshotPath(path, snapshots.StartTime, snapshots.ToldCount + 1);
        return true;
    }

    internal static void SetSnapshotTold()
    {
        State.MemorySnapshots.ToldCount++;
    }

    private static void TakeSnapshot(ref DevUiState state)
    {
        ref var snapshots = ref state.MemorySnapshots;
        if (!CanTakeSnapshots)
        {
            return;
        }

        if (snapshots.StartTime == default)
        {
            snapshots.StartTime = DateTime.Now;
        }

        snapshots.FrameNumber = Profiler.NewestFrameNumber + 1;
        var number = snapshots.SavedCount + 1;
        var isSaved = SaveSnapshot(snapshots.StartTime, number);
        if (isSaved)
        {
            snapshots.SavedCount = number;
            MarkSnapshot(ref state.MemorySamples, number);
        }

        snapshots.Notice = isSaved ? DevUiMemorySnapshotNotice.Saved : DevUiMemorySnapshotNotice.NotSaved;
    }

    private static bool SaveSnapshot(DateTime startTime, int number)
    {
        var path = Memory.LocalStack.CreateStringBounded(SnapshotPathCapacity);
        WriteSnapshotPath(path, startTime, number);
        var file = new DevUiMemorySnapshotFile
        {
            Writer = File.Create(FileFolder.PlayerData, path),
            Text = Memory.LocalStack.CreateStringBounded(SnapshotBytesAtOnce + LongestSnapshotLineBytes)
        };
        file.HasFailed = !file.Writer.IsOpen;
        WriteSnapshot(ref file, number);
        WriteSnapshotText(ref file);
        file.Writer.Close();
        if (file.HasFailed && file.Writer.IsOpen)
        {
            Log.Error("The memory snapshot '{0}' couldn't be written, so it isn't whole."u8, path);
        }

        file.Text.Destroy();
        path.Destroy();
        return !file.HasFailed;
    }

    private static void WriteSnapshotPath(
        StringBounded path,
        DateTime startTime,
        int number)
    {
        _ = path.AppendFormat("snapshots/{0:yyyy-MM-dd_HH-mm-ss-fff}_{1}.txt"u8, startTime, number);
    }

    private static void WriteSnapshot(ref DevUiMemorySnapshotFile file, int number)
    {
        _ = file.Text.AppendFormat("dna memory snapshot\t{0}\n"u8, SnapshotVersion);
        _ = file.Text.AppendFormat("number\t{0}\n"u8, number);
        _ = file.Text.AppendFormat("seconds\t{0:F3}\n"u8, Ui.State.Time.TotalSeconds);
        WriteSnapshotBudgets(ref file);
        WriteSnapshotAllocators(ref file);
        WriteSnapshotBlocks(ref file);
        WriteSnapshotStacks(ref file);
        _ = file.Text.Append("end\n"u8);
    }

    private static void WriteSnapshotBudgets(ref DevUiMemorySnapshotFile file)
    {
        foreach (ref readonly var budget in Memory.Budgets)
        {
            _ = file.Text.AppendFormat(
                "budget\t{0}\t{1}\t{2}"u8,
                budget.Handle.Slot,
                budget.Allocated,
                budget.Limit);
            _ = file.Text.AppendFormat(
                "\t{0}\t{1}\t{2}\n"u8,
                budget.Peak,
                budget.IsMeasured ? 1 : 0,
                budget.Name);
            WriteSnapshotTextIfLong(ref file);
        }
    }

    private static void WriteSnapshotAllocators(ref DevUiMemorySnapshotFile file)
    {
        for (var slot = 1u; slot <= MemoryRegistryFunctions.GetHighestAllocatorId(); slot++)
        {
            if (!MemoryRegistryFunctions.TryGetAllocatorHandle(slot, out var handle))
            {
                continue;
            }

            ref var allocator = ref MemoryRegistryFunctions.GetAllocator(handle);
            _ = file.Text.AppendFormat(
                "allocator\t{0}\t{1}\t{2}"u8,
                slot,
                allocator.Budget.Slot,
                allocator.Source.Slot);
            _ = file.Text.AppendFormat(
                "\t{0}\t{1}\t{2}\t{3}\n"u8,
                handle.Generation,
                Volatile.Read(ref allocator.AllocatedBytes),
                Volatile.Read(ref allocator.LiveCount),
                allocator.Name);
            WriteSnapshotTextIfLong(ref file);
        }
    }

    private static void WriteSnapshotBlocks(ref DevUiMemorySnapshotFile file)
    {
        for (var i = 0; i < MemoryLiveBlockShards.Count; i++)
        {
            ref var shard = ref MemoryRegistryFunctions.GetLiveBlocks(i);
            shard.Lock.Enter();
            for (var n = 0; n < shard.Capacity; n++)
            {
                ref readonly var block = ref shard.GetEntry(n);
                if (block.IsLent)
                {
                    _ = file.Text.AppendFormat(
                        "block\t{0}\t{1}\t{2}\t{3}\n"u8,
                        block.Number,
                        block.AllocatorId,
                        (long)block.Size,
                        new MemoryCallSite(block.CallSite));
                    WriteSnapshotTextIfLong(ref file);
                }
            }

            shard.Lock.Exit();
        }
    }

    private static void WriteSnapshotStacks(ref DevUiMemorySnapshotFile file)
    {
        for (var address = MemoryStackFunctions.GetFirst(); address != null; address = MemoryStackFunctions.Get(address).Next)
        {
            ref readonly var stack = ref MemoryStackFunctions.Get(address);
            if (stack.Allocator.IsNone)
            {
                continue;
            }

            _ = file.Text.AppendFormat("stack\t{0}-{1}"u8, (long)address, stack.Generation);
            _ = file.Text.AppendFormat(
                "\t{0}\t{1}\t{2}\n"u8,
                stack.Allocator.Slot,
                stack.CapacityBytes,
                new MemoryCallSite(stack.CallSite));
            WriteSnapshotTextIfLong(ref file);
        }
    }

    private static void WriteSnapshotTextIfLong(ref DevUiMemorySnapshotFile file)
    {
        if (file.Text.Length >= SnapshotBytesAtOnce)
        {
            WriteSnapshotText(ref file);
        }
    }

    private static void WriteSnapshotText(ref DevUiMemorySnapshotFile file)
    {
        if (!file.HasFailed)
        {
            file.HasFailed = file.Writer.Write(file.Text.AsUtf8()).IsError;
        }

        file.Text.Clear();
    }

    private static StringSpan GetSnapshotNotice(ref UiState state)
    {
        ref readonly var snapshots = ref State.MemorySnapshots;
        if (snapshots.Notice == DevUiMemorySnapshotNotice.NotSaved)
        {
            return "The snapshot couldn't be saved. The log says why."u8;
        }

        state.Text.Clear();
        _ = state.Text.AppendFormat("Snapshot {0} saved."u8, snapshots.SavedCount);
        if (snapshots.IsStartedByStudio)
        {
            _ = state.Text.Append(" Open it in DNA Studio."u8);
        }

        return state.Text;
    }

    private static void AddSnapshotNotice(
        ref UiState state,
        in UiRectangle window,
        float top)
    {
        var textTop = top + ((NoticeHeight - UiTextStyles.LabelHeight) / 2);
        var isSaved = State.MemorySnapshots.Notice == DevUiMemorySnapshotNotice.Saved;
        AddRowLine(window, top + NoticeHeight);
        Ui.AddText(new Vector2(window.Position.X + UiSizes.Space2, textTop), GetSnapshotNotice(ref state), isSaved ? Ui.Colors.Text : Ui.Colors.Error);
    }

    private static void AddSnapshotHint(ref Vector2 position)
    {
        if (CanTakeSnapshots)
        {
            AddHint(
                ref position,
                Input.GetKeyName(Key.C),
                "View"u8,
                "Take snapshot"u8);
        }
    }
}
