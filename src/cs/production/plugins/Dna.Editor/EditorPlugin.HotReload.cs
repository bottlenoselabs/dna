// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static ReadOnlySpan<byte> BuildAssetyardPath => "BuildAssetyard.txt"u8;

    private static ReadOnlySpan<byte> WatchAssetsPath => "WatchAssets.txt"u8;

    private static ReadOnlySpan<byte> BuildWatchCodePath => "BuildWatchCode.txt"u8;

    private static ReadOnlySpan<byte> WatchCodePath => "WatchCode.txt"u8;

    private static void InitializeHotReload()
    {
        var canStart = Game.HasWindow && !Game.IsRecordingOrReplaying;
        State.Assetyard.CanStart = canStart && Files.Exists(FileFolder.Game, WatchAssetsPath);
        State.WatchCode.CanStart = canStart && Files.Exists(FileFolder.Game, WatchCodePath);
        State.CanHotReload = State.Assetyard.CanStart || State.WatchCode.CanStart;
        State.IsHotReloading = State.CanHotReload;
    }

    private static void StopHotReload()
    {
        State.CanHotReload = false;
        State.IsHotReloading = false;
        State.Assetyard.Program.Destroy();
        State.Assetyard = default;
        State.WatchCode.Program.Destroy();
        State.WatchCode = default;
    }

    private static void UpdateHotReload()
    {
        UpdateTool(
            ref State.Assetyard,
            "Assetyard"u8,
            BuildAssetyardPath,
            WatchAssetsPath);
        UpdateTool(
            ref State.WatchCode,
            "WatchCode"u8,
            BuildWatchCodePath,
            WatchCodePath);

        var isAssetyardOut = !State.Assetyard.CanStart || State.Assetyard.HasFailed;
        var isWatchCodeOut = !State.WatchCode.CanStart || State.WatchCode.HasFailed;
        if (isAssetyardOut && isWatchCodeOut)
        {
            State.IsHotReloading = false;
        }
    }

    private static void UpdateTool(
        ref HotReloadTool tool,
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> buildPath,
        ReadOnlySpan<byte> watchPath)
    {
        if (tool.Program.HasEnded(out var exitCode))
        {
            tool.Program.Destroy();
            var isBuilt = tool.IsBuilding && exitCode == 0;
            tool.IsBuilding = false;
            if (isBuilt && State.IsHotReloading)
            {
                StartTool(
                    ref tool,
                    name,
                    watchPath);
            }
            else if (!isBuilt && !tool.IsStopping)
            {
                tool.HasFailed = true;
                Log.Warning("Hot Reload is off for {0}, because it ended with the exit code {1}. Its messages are in the game's terminal"u8, name, exitCode);
            }

            tool.IsStopping = false;
        }

        if (!State.IsHotReloading)
        {
            tool.HasFailed = false;
            if (tool.Program.IsAlive && !tool.IsStopping)
            {
                tool.Program.CloseInput();
                tool.IsStopping = true;
            }

            return;
        }

        var isAnyBuilding = State.Assetyard.IsBuilding || State.WatchCode.IsBuilding;
        if (tool.CanStart && !tool.HasFailed && !tool.Program.IsAlive && !isAnyBuilding)
        {
            StartTool(
                ref tool,
                name,
                buildPath);
            tool.IsBuilding = tool.Program.IsAlive;
        }
    }

    private static void StartTool(
        ref HotReloadTool tool,
        ReadOnlySpan<byte> name,
        ReadOnlySpan<byte> commandPath)
    {
        var file = Files.Open(FileFolder.Game, commandPath);
        var read = file.ReadAll(Memory.Allocator, out var arguments);
        file.Close();
        if (read.IsError)
        {
            tool.HasFailed = true;
            Log.Error("Hot Reload is off for {0}, because {1} couldn't be read: {2}"u8, name, commandPath, read.Error);
            return;
        }

        var started = ChildProgram.Create(arguments.Bytes);
        Memory.Allocator.Free(arguments);
        if (started.IsError)
        {
            tool.HasFailed = true;
            Log.Error("Hot Reload is off for {0}, because it couldn't be started: {1}"u8, name, started.Error);
            return;
        }

        tool.Program = started.Value;
    }

    private static void ShowHotReload()
    {
        var options = new EditorUiButtonOptions { IsDisabled = !State.CanHotReload };
        _ = EditorUi.ToggleButton(
            "Hot Reload"u8,
            ref State.IsHotReloading,
            UiIcon.Bolt,
            options);
    }
}
