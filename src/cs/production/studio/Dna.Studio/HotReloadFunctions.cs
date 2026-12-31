// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class HotReloadFunctions
{
    private const int MaximumDiagnosticLineBytes = 1024;
    private const int AssetProblemsFieldIndex = 6;

    private static ReadOnlySpan<byte> ReloadPrefix => "reload "u8;

    private static ReadOnlySpan<byte> CookedPrefix => "assetyard: Cooked "u8;

    private static ReadOnlySpan<byte> WatchingPrefix => "assetyard: Watching "u8;

    private static StringSpan BuildAssetyardFile => "BuildAssetyard.txt"u8;

    private static StringSpan WatchAssetsFile => "WatchAssets.txt"u8;

    private static StringSpan BuildWatchCodeFile => "BuildWatchCode.txt"u8;

    private static StringSpan WatchCodeFile => "WatchCode.txt"u8;

    private static StringSpan CookedAssetsFile => "CookedAssets.txt"u8;

    private static StringSpan CodeStateFile => "CodeState.txt"u8;

    public static void Start(ref HotReload hotReload, in GameRun run)
    {
        hotReload.OutputFolder.Clear();
        hotReload.AssetListPath.Clear();
        hotReload.CodeErrors.Clear();
        hotReload.AssetListText.Clear();
        hotReload.Events.Clear();
        _ = hotReload.AssetyardOutput.TakeRest();
        hotReload.CodeState = HotReloadCodeState.Ready;
        hotReload.CodeErrorCount = 0;
        hotReload.FailedAssetCount = 0;
        hotReload.NextEventSlot = 0;
        hotReload.HasSuccessFlash = false;
        hotReload.HasBuildStartTime = false;
        hotReload.NextPollTime = default;
        hotReload.Assetyard.HasFailed = false;
        hotReload.WatchCode.HasFailed = false;

        var outputFolder = run.ProgramPath.IsAlive && !run.ProgramPath.IsEmpty ? GameListFunctions.GetFolder(run.ProgramPath) : default;
        _ = hotReload.OutputFolder.Append(outputFolder);
        hotReload.Assetyard.CanStart = HasFile(outputFolder, BuildAssetyardFile) && HasFile(outputFolder, WatchAssetsFile);
        hotReload.WatchCode.CanStart = HasFile(outputFolder, BuildWatchCodeFile) && HasFile(outputFolder, WatchCodeFile);
        if (!outputFolder.IsEmpty)
        {
            FindAssetListPath(ref hotReload, outputFolder);
        }
        RunLogFunctions.Open(ref hotReload.ToolLog, "hot-reload-assetyard.txt"u8);
        hotReload.IsActive = true;
    }

    public static void Stop(ref HotReload hotReload)
    {
        hotReload.IsActive = false;
        hotReload.Assetyard.CanStart = false;
        hotReload.WatchCode.CanStart = false;
        hotReload.Assetyard.HasFailed = false;
        hotReload.WatchCode.HasFailed = false;
        hotReload.CodeState = HotReloadCodeState.Ready;
        hotReload.CodeErrorCount = 0;
        hotReload.FailedAssetCount = 0;
        hotReload.HasSuccessFlash = false;
        hotReload.HasBuildStartTime = false;
        StopTool(ref hotReload.Assetyard);
        StopTool(ref hotReload.WatchCode);
        hotReload.ToolLog.Writer.Close();
        hotReload.ToolLog.Writer = default;
    }

    public static void Update(
        ref HotReload hotReload,
        in GameRun run,
        ref Diagnostics diagnostics,
        bool isAssetyardFree,
        DateTime now)
    {
        var shouldRun = run.Step == GameRunStep.Playing && run.Kind == GameRunKind.Playing && !run.IsStopping;
        if (shouldRun && !hotReload.IsActive)
        {
            Start(ref hotReload, run);
        }
        else if (!shouldRun && hotReload.IsActive)
        {
            Stop(ref hotReload);
        }

        var gameFolder = run.Project.IsAlive && !run.Project.IsEmpty ? GameListFunctions.GetFolder(run.Project) : default;
        var isAnyBuilding = hotReload.Assetyard.IsBuilding || hotReload.WatchCode.IsBuilding;
        UpdateTool(
            ref hotReload,
            ref hotReload.Assetyard,
            "Assetyard"u8,
            BuildAssetyardFile,
            WatchAssetsFile,
            !isAnyBuilding && isAssetyardFree,
            true,
            ref diagnostics,
            gameFolder);
        isAnyBuilding = hotReload.Assetyard.IsBuilding || hotReload.WatchCode.IsBuilding;
        UpdateTool(
            ref hotReload,
            ref hotReload.WatchCode,
            "WatchCode"u8,
            BuildWatchCodeFile,
            WatchCodeFile,
            !isAnyBuilding,
            false,
            ref diagnostics,
            gameFolder);

        var isAssetyardOut = !hotReload.Assetyard.CanStart || hotReload.Assetyard.HasFailed;
        var isWatchCodeOut = !hotReload.WatchCode.CanStart || hotReload.WatchCode.HasFailed;
        if (hotReload.IsActive && hotReload.CanHotReload && isAssetyardOut && isWatchCodeOut)
        {
            hotReload.IsEnabled = false;
        }

        var shouldCheckAssets = ReadAssetyardOutput(ref hotReload);
        var readBytesBefore = hotReload.ToolLog.ReadBytes;
        RunLogFunctions.Read(
            ref hotReload.ToolLog,
            ref diagnostics,
            gameFolder);
        shouldCheckAssets |= hotReload.ToolLog.ReadBytes > readBytesBefore;

        if (hotReload.IsActive && hotReload.IsEnabled && (shouldCheckAssets || now >= hotReload.NextPollTime))
        {
            hotReload.NextPollTime = now.AddTicks(HotReload.PollTicks);
            if (hotReload.WatchCode.IsWatching)
            {
                PollCodeState(
                    ref hotReload,
                    ref diagnostics,
                    gameFolder,
                    now);
            }

            if (hotReload.Assetyard.IsWatching)
            {
                PollAssetProblems(
                    ref hotReload,
                    now);
            }
        }

        ExpireFlash(ref hotReload, now);
    }

    internal static void ExpireFlash(ref HotReload hotReload, DateTime now)
    {
        if (hotReload.HasSuccessFlash && now - hotReload.LastSuccessTime >= TimeSpan.FromTicks(HotReload.FlashTicks))
        {
            hotReload.HasSuccessFlash = false;
        }
    }

    public static bool TryReadReload(
        ref HotReload hotReload,
        StringSpan line,
        DateTime now)
    {
        var utf8 = line.AsUtf8();
        if (!utf8.StartsWith(ReloadPrefix))
        {
            return false;
        }

        var path = utf8[ReloadPrefix.Length..].Trim((byte)' ');
        if (path.IsEmpty)
        {
            return false;
        }

        RecordEvent(
            ref hotReload,
            HotReloadEventKind.Reloaded,
            GetDisplayName(path),
            default,
            0,
            now);
        return true;
    }

    public static StringSpan GetAsset(in HotReload hotReload, in HotReloadEvent reloadEvent)
    {
        return hotReload.EventText.Bytes.Slice(reloadEvent.AssetOffset, reloadEvent.AssetLength);
    }

    public static StringSpan GetError(in HotReload hotReload, in HotReloadEvent reloadEvent)
    {
        return hotReload.EventText.Bytes.Slice(reloadEvent.ErrorOffset, reloadEvent.ErrorLength);
    }

    public static void WriteStatus(
        in HotReload hotReload,
        StringBounded label,
        out UiIcon icon,
        out ColorSrgb iconColor)
    {
        label.Clear();
        if (hotReload.CodeState == HotReloadCodeState.Failed)
        {
            icon = UiIcon.Error;
            iconColor = Ui.Colors.Error;
            _ = label.Append("Code failed"u8);
        }
        else if (hotReload.FailedAssetCount > 0)
        {
            icon = UiIcon.Error;
            iconColor = Ui.Colors.Error;
            _ = label.AppendFormat("{0} failed to reload"u8, hotReload.FailedAssetCount);
        }
        else if (hotReload.CodeState == HotReloadCodeState.Building)
        {
            icon = UiIcon.Refresh;
            iconColor = Ui.Colors.TextMuted;
            _ = label.Append("Building code"u8);
        }
        else if (hotReload.IsWorking)
        {
            icon = UiIcon.Refresh;
            iconColor = Ui.Colors.TextMuted;
            _ = label.Append("Starting hot reload"u8);
        }
        else if (hotReload.CodeState == HotReloadCodeState.Unchanged)
        {
            icon = UiIcon.Warning;
            iconColor = Ui.Colors.Warning;
            _ = label.Append("No change: rebuild game"u8);
        }
        else if (hotReload.HasSuccessFlash && !hotReload.Events.IsEmpty && hotReload.Events[0].Kind == HotReloadEventKind.Reloaded)
        {
            icon = UiIcon.Success;
            iconColor = Ui.Colors.Success;
            WriteReloadedStatus(hotReload, label, hotReload.Events[0]);
        }
        else
        {
            var isOn = hotReload.IsEnabled && (!hotReload.IsActive || hotReload.CanHotReload);
            icon = UiIcon.Bolt;
            iconColor = isOn ? Ui.Colors.Success : Ui.Colors.TextMuted;
            _ = label.Append(isOn ? "Hot reload on"u8 : "Hot reload off"u8);
        }
    }

    internal static HotReloadCodeState ParseCodeState(ReadOnlySpan<byte> text)
    {
        if (text.SequenceEqual("Building"u8))
        {
            return HotReloadCodeState.Building;
        }

        if (text.SequenceEqual("Failed"u8))
        {
            return HotReloadCodeState.Failed;
        }

        return text.SequenceEqual("Unchanged"u8) ? HotReloadCodeState.Unchanged : HotReloadCodeState.Ready;
    }

    internal static void ApplyCodeState(
        ref HotReload hotReload,
        ReadOnlySpan<byte> text,
        ref Diagnostics diagnostics,
        StringSpan gameFolder,
        DateTime now)
    {
        var remaining = text;
        var state = ParseCodeState(TakeLine(ref remaining));
        if (state == HotReloadCodeState.Building)
        {
            if (hotReload.CodeState != HotReloadCodeState.Building)
            {
                hotReload.BuildStartTime = now;
                hotReload.HasBuildStartTime = true;
            }

            hotReload.CodeState = HotReloadCodeState.Building;
            return;
        }

        if (text.SequenceEqual(hotReload.CodeErrors.AsUtf8()) && hotReload.CodeState == state)
        {
            return;
        }

        var wasBuilding = hotReload.CodeState == HotReloadCodeState.Building;
        var wasFailed = hotReload.CodeState == HotReloadCodeState.Failed;
        var elapsedMs = hotReload.HasBuildStartTime ? Math.Max(0, (int)(now - hotReload.BuildStartTime).TotalMilliseconds) : 0;
        hotReload.HasBuildStartTime = false;
        hotReload.CodeState = state;
        hotReload.CodeErrors.Clear();
        _ = hotReload.CodeErrors.Append(text);
        hotReload.CodeErrorCount = 0;

        if (state == HotReloadCodeState.Failed)
        {
            RecordCodeErrors(
                ref hotReload,
                remaining,
                ref diagnostics,
                gameFolder,
                elapsedMs,
                now);
            return;
        }

        if (state == HotReloadCodeState.Ready && (wasBuilding || wasFailed))
        {
            RecordEvent(
                ref hotReload,
                HotReloadEventKind.Reloaded,
                "Code"u8,
                default,
                elapsedMs,
                now);
        }
    }

    internal static void ApplyAssetList(
        ref HotReload hotReload,
        ReadOnlySpan<byte> text,
        DateTime now)
    {
        if (text.SequenceEqual(hotReload.AssetListText.AsUtf8()))
        {
            return;
        }

        hotReload.AssetListText.Clear();
        _ = hotReload.AssetListText.Append(text);
        var failedCount = 0;
        ReadOnlySpan<byte> firstAsset = default;
        ReadOnlySpan<byte> firstError = default;
        var remaining = text;
        while (!remaining.IsEmpty)
        {
            var line = TakeLine(ref remaining);
            if (line.IsEmpty)
            {
                continue;
            }

            var fields = line;
            var rawPath = TakeTabField(ref fields);
            for (var i = 1; i < AssetProblemsFieldIndex; i++)
            {
                _ = TakeTabField(ref fields);
            }

            var problem = TakeTabField(ref fields);
            if (problem.IsEmpty)
            {
                continue;
            }

            failedCount++;
            if (firstAsset.IsEmpty)
            {
                firstAsset = GetDisplayName(rawPath);
                firstError = problem;
            }
        }

        var hadMoreFailures = failedCount > hotReload.FailedAssetCount;
        hotReload.FailedAssetCount = failedCount;
        if (hadMoreFailures && !firstAsset.IsEmpty)
        {
            RecordEvent(
                ref hotReload,
                HotReloadEventKind.Failed,
                firstAsset,
                firstError,
                0,
                now);
        }
    }

    internal static void RecordEvent(
        ref HotReload hotReload,
        HotReloadEventKind kind,
        ReadOnlySpan<byte> asset,
        ReadOnlySpan<byte> error,
        int milliseconds,
        DateTime now)
    {
        var slot = hotReload.NextEventSlot;
        hotReload.NextEventSlot = (slot + 1) % HotReload.MaximumEventCount;
        var slotOffset = slot * HotReload.SlotBytes;
        var assetLength = Math.Min(asset.Length, HotReload.MaximumAssetBytes);
        var errorLength = Math.Min(error.Length, HotReload.MaximumErrorBytes);
        var destination = hotReload.EventText.Bytes;
        asset[..assetLength].CopyTo(destination.Slice(slotOffset, assetLength));
        error[..errorLength].CopyTo(destination.Slice(slotOffset + HotReload.MaximumAssetBytes, errorLength));

        var events = hotReload.Events.AsSpan();
        if (hotReload.Events.Count < HotReload.MaximumEventCount)
        {
            _ = hotReload.Events.Add(default);
            events = hotReload.Events.AsSpan();
        }

        if (events.Length > 1)
        {
            events[..^1].CopyTo(events[1..]);
        }

        ref var first = ref events[0];
        first.Time = now;
        first.Kind = kind;
        first.AssetOffset = slotOffset;
        first.AssetLength = assetLength;
        first.ErrorOffset = slotOffset + HotReload.MaximumAssetBytes;
        first.ErrorLength = errorLength;
        first.Milliseconds = milliseconds;
        if (kind == HotReloadEventKind.Reloaded)
        {
            hotReload.LastSuccessTime = now;
            hotReload.HasSuccessFlash = true;
        }
    }

    internal static ReadOnlySpan<byte> GetDisplayName(ReadOnlySpan<byte> path)
    {
        var separator = path.LastIndexOfAny((byte)'/', (byte)'\\');
        return separator >= 0 ? path[(separator + 1)..] : path;
    }

    private static void WriteReloadedStatus(
        in HotReload hotReload,
        StringBounded label,
        in HotReloadEvent reloadEvent)
    {
        var asset = GetAsset(hotReload, reloadEvent);
        if (reloadEvent.Milliseconds > 0)
        {
            _ = label.AppendFormat("Reloaded {0} · {1:F1} s"u8, asset, reloadEvent.Milliseconds / 1000f);
        }
        else
        {
            _ = label.AppendFormat("Reloaded {0}"u8, asset);
        }
    }

    private static void RecordCodeErrors(
        ref HotReload hotReload,
        ReadOnlySpan<byte> lines,
        ref Diagnostics diagnostics,
        StringSpan gameFolder,
        int elapsedMs,
        DateTime now)
    {
        var firstSource = ReadOnlySpan<byte>.Empty;
        var firstMessage = ReadOnlySpan<byte>.Empty;
        var remaining = lines;
        while (!remaining.IsEmpty)
        {
            var line = TakeLine(ref remaining);
            if (line.IsEmpty)
            {
                continue;
            }

            var fields = line;
            var time = TakeTabField(ref fields);
            var source = TakeTabField(ref fields);
            var message = fields;
            if (hotReload.CodeErrorCount == 0)
            {
                firstSource = source.IsEmpty ? "Code"u8 : GetDisplayName(source);
                firstMessage = message;
            }

            hotReload.CodeErrorCount++;
            AddCodeErrorToDiagnostics(
                ref diagnostics,
                time,
                source,
                message,
                gameFolder,
                now);
        }

        if (hotReload.CodeErrorCount > 0)
        {
            RecordEvent(
                ref hotReload,
                HotReloadEventKind.Failed,
                firstSource,
                firstMessage,
                elapsedMs,
                now);
        }
    }

    private static void AddCodeErrorToDiagnostics(
        ref Diagnostics diagnostics,
        ReadOnlySpan<byte> time,
        ReadOnlySpan<byte> source,
        ReadOnlySpan<byte> message,
        StringSpan gameFolder,
        DateTime now)
    {
        var text = Memory.LocalStack.CreateStringBounded(MaximumDiagnosticLineBytes);
        if (time.Length == 12)
        {
            _ = text.Append(time);
        }
        else
        {
            _ = text.AppendFormat("{0:HH:mm:ss.fff}"u8, now);
        }

        _ = text.Append(" fail"u8);
        if (!source.IsEmpty)
        {
            _ = text.Append(" ("u8);
            _ = text.Append(source);
            _ = text.Append(")"u8);
        }

        _ = text.Append(": "u8);
        _ = text.Append(message);
        DiagnosticsFunctions.AddLine(
            ref diagnostics,
            text,
            gameFolder);
        text.Destroy();
    }

    private static void UpdateTool(
        ref HotReload hotReload,
        ref HotReloadTool tool,
        StringSpan name,
        StringSpan buildFile,
        StringSpan watchFile,
        bool canStartBuild,
        bool isAssetyard,
        ref Diagnostics diagnostics,
        StringSpan gameFolder)
    {
        if (tool.Program.HasEnded(out var exitCode))
        {
            tool.Program.Destroy();
            var isBuilt = tool.IsBuilding && exitCode == 0;
            tool.IsBuilding = false;
            var wasStopping = tool.IsStopping;
            tool.IsStopping = false;
            if (isBuilt && hotReload.IsActive && hotReload.IsEnabled)
            {
                StartTool(
                    ref tool,
                    hotReload.OutputFolder,
                    name,
                    watchFile,
                    isAssetyard,
                    ref hotReload.ToolLog,
                    ref diagnostics,
                    gameFolder);
            }
            else if (!isBuilt && !wasStopping && hotReload.IsActive && hotReload.IsEnabled)
            {
                tool.HasFailed = true;
                AddWarning(
                    ref diagnostics,
                    name,
                    "ended with exit code"u8,
                    exitCode,
                    gameFolder);
            }
        }

        if (!hotReload.IsActive || !hotReload.IsEnabled)
        {
            tool.HasFailed = false;
            StopTool(ref tool);
            return;
        }

        if (tool.CanStart && !tool.HasFailed && !tool.Program.IsAlive && canStartBuild)
        {
            StartTool(
                ref tool,
                hotReload.OutputFolder,
                name,
                buildFile,
                isAssetyard,
                ref hotReload.ToolLog,
                ref diagnostics,
                gameFolder);
            tool.IsBuilding = tool.Program.IsAlive;
        }
    }

    private static void StartTool(
        ref HotReloadTool tool,
        StringSpan outputFolder,
        StringSpan name,
        StringSpan commandFile,
        bool isAssetyard,
        ref RunLog toolLog,
        ref Diagnostics diagnostics,
        StringSpan gameFolder)
    {
        var path = MakePath(outputFolder, commandFile);
        var file = Files.Open(FileFolder.System, path);
        var read = file.ReadAll(Memory.Allocator, out var arguments);
        file.Close();
        path.Destroy();
        if (read.IsError)
        {
            tool.HasFailed = true;
            AddWarning(
                ref diagnostics,
                name,
                "couldn't read its command file"u8,
                0,
                gameFolder);
            return;
        }

        var options = new ChildProgramOptions
        {
            IsOutputRead = isAssetyard,
            ErrorFile = isAssetyard ? toolLog.Writer : default
        };
        var started = ChildProgram.Create(arguments.Bytes, options);
        Memory.Allocator.Free(arguments);
        if (started.IsError)
        {
            tool.HasFailed = true;
            AddWarning(
                ref diagnostics,
                name,
                "couldn't be started"u8,
                0,
                gameFolder);
            return;
        }

        tool.Program = started.Value;
    }

    private static void StopTool(ref HotReloadTool tool)
    {
        if (!tool.Program.IsAlive || tool.IsStopping)
        {
            return;
        }

        if (tool.IsBuilding)
        {
            tool.Program.Stop();
        }
        else
        {
            tool.Program.CloseInput();
        }

        tool.IsStopping = true;
    }

    private static bool ReadAssetyardOutput(ref HotReload hotReload)
    {
        if (!hotReload.Assetyard.Program.IsAlive || hotReload.Assetyard.IsBuilding)
        {
            return false;
        }

        var shouldCheck = false;
        int length;
        do
        {
            length = hotReload.Assetyard.Program.ReadOutput(hotReload.AssetyardOutput.GetFree(), out _);
            hotReload.AssetyardOutput.Advance(length);
            while (hotReload.AssetyardOutput.TryTakeLine(out var line))
            {
                var utf8 = line.AsUtf8();
                if (utf8.StartsWith(CookedPrefix) || utf8.StartsWith(WatchingPrefix))
                {
                    shouldCheck = true;
                }
            }
        }
        while (length > 0);

        return shouldCheck;
    }

    private static void PollCodeState(
        ref HotReload hotReload,
        ref Diagnostics diagnostics,
        StringSpan gameFolder,
        DateTime now)
    {
        var path = MakePath(hotReload.OutputFolder, CodeStateFile);
        if (!Files.Exists(FileFolder.System, path))
        {
            path.Destroy();
            return;
        }

        var file = Files.Open(FileFolder.System, path);
        var read = file.ReadAll(Memory.Allocator, out var text);
        file.Close();
        path.Destroy();
        if (read.IsError)
        {
            return;
        }

        ApplyCodeState(
            ref hotReload,
            text.Bytes,
            ref diagnostics,
            gameFolder,
            now);
        Memory.Allocator.Free(text);
    }

    private static void PollAssetProblems(ref HotReload hotReload, DateTime now)
    {
        if (hotReload.AssetListPath.IsEmpty || !Files.Exists(FileFolder.System, hotReload.AssetListPath))
        {
            return;
        }

        var file = Files.Open(FileFolder.System, hotReload.AssetListPath);
        var read = file.ReadAll(Memory.Allocator, out var text);
        file.Close();
        if (read.IsError)
        {
            return;
        }

        ApplyAssetList(
            ref hotReload,
            text.Bytes,
            now);
        Memory.Allocator.Free(text);
    }

    private static void FindAssetListPath(ref HotReload hotReload, StringSpan outputFolder)
    {
        var markerPath = MakePath(outputFolder, CookedAssetsFile);
        if (!Files.Exists(FileFolder.System, markerPath))
        {
            markerPath.Destroy();
            return;
        }

        var file = Files.Open(FileFolder.System, markerPath);
        var read = file.ReadAll(Memory.Allocator, out var marker);
        file.Close();
        markerPath.Destroy();
        if (read.IsError)
        {
            return;
        }

        var folder = marker.Bytes.TrimEnd("\r\n/\\"u8);
        if (!folder.IsEmpty)
        {
            if (TrySetAssetList(ref hotReload, folder, ".metal.assets"u8)
                || TrySetAssetList(ref hotReload, folder, ".vulkan.assets"u8)
                || TrySetAssetList(ref hotReload, folder, ".webgpu.assets"u8))
            {
                Memory.Allocator.Free(marker);
                return;
            }
        }

        Memory.Allocator.Free(marker);
    }

    private static bool TrySetAssetList(
        ref HotReload hotReload,
        ReadOnlySpan<byte> folder,
        ReadOnlySpan<byte> fileName)
    {
        var path = MakePath(folder, fileName);
        var exists = Files.Exists(FileFolder.System, path);
        if (exists)
        {
            hotReload.AssetListPath.Clear();
            _ = hotReload.AssetListPath.Append(path);
        }

        path.Destroy();
        return exists;
    }

    private static bool HasFile(StringSpan folder, StringSpan fileName)
    {
        if (folder.IsEmpty)
        {
            return false;
        }

        var path = MakePath(folder, fileName);
        var exists = Files.Exists(FileFolder.System, path);
        path.Destroy();
        return exists;
    }

    private static StringBounded MakePath(StringSpan folder, StringSpan fileName)
    {
        var path = Memory.LocalStack.CreateStringBounded(folder.Length + 1 + fileName.Length);
        _ = path.Append(folder);
        _ = path.Append("/"u8);
        _ = path.Append(fileName);
        return path;
    }

    private static ReadOnlySpan<byte> TakeLine(scoped ref ReadOnlySpan<byte> remaining)
    {
        var length = remaining.IndexOf((byte)'\n');
        var line = (length < 0 ? remaining : remaining[..length]).TrimEnd((byte)'\r');
        remaining = length < 0 ? default : remaining[(length + 1)..];
        return line;
    }

    private static ReadOnlySpan<byte> TakeTabField(scoped ref ReadOnlySpan<byte> remaining)
    {
        var length = remaining.IndexOf((byte)'\t');
        var field = length < 0 ? remaining : remaining[..length];
        remaining = length < 0 ? default : remaining[(length + 1)..];
        return field;
    }

    private static void AddWarning(
        ref Diagnostics diagnostics,
        StringSpan name,
        StringSpan reason,
        int exitCode,
        StringSpan gameFolder)
    {
        var text = Memory.LocalStack.CreateStringBounded(MaximumDiagnosticLineBytes);
        if (exitCode != 0)
        {
            _ = text.AppendFormat("DNA Studio: warning: Hot reload is off for {0}, because it {1} {2}."u8, name, reason, exitCode);
        }
        else
        {
            _ = text.AppendFormat("DNA Studio: warning: Hot reload is off for {0}, because it {1}."u8, name, reason);
        }

        DiagnosticsFunctions.AddLine(
            ref diagnostics,
            text,
            gameFolder);
        text.Destroy();
    }
}
