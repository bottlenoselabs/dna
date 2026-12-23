// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static ReadOnlySpan<byte> WatchAssetsPath => "WatchAssets.txt"u8;

    private static void InitializeHotReload()
    {
        State.CanHotReload = Game.HasWindow && !Game.IsRecordingOrReplaying && Files.Exists(FileFolder.Game, WatchAssetsPath);
        State.IsHotReloading = State.CanHotReload;
    }

    private static void StopHotReload()
    {
        State.CanHotReload = false;
        State.IsHotReloading = false;
        State.IsAssetyardStopping = false;
        State.Assetyard.Destroy();
    }

    private static void UpdateHotReload()
    {
        if (State.Assetyard.HasEnded(out var exitCode))
        {
            State.Assetyard.Destroy();
            if (!State.IsAssetyardStopping)
            {
                State.IsHotReloading = false;
                Log.Warning("Hot Reload is off, because Assetyard ended with the exit code {0}. Its messages are in the game's terminal"u8, exitCode);
            }

            State.IsAssetyardStopping = false;
        }

        if (!State.IsHotReloading && State.Assetyard.IsAlive && !State.IsAssetyardStopping)
        {
            State.Assetyard.CloseInput();
            State.IsAssetyardStopping = true;
        }

        if (State.IsHotReloading && !State.Assetyard.IsAlive)
        {
            StartAssetyard();
        }
    }

    private static void StartAssetyard()
    {
        var file = Files.Open(FileFolder.Game, WatchAssetsPath);
        var read = file.ReadAll(Memory.Allocator, out var arguments);
        file.Close();
        if (read.IsError)
        {
            State.IsHotReloading = false;
            Log.Error("Hot Reload is off, because WatchAssets.txt couldn't be read: {0}"u8, read.Error);
            return;
        }

        var started = ChildProgram.Create(arguments.Bytes);
        Memory.Allocator.Free(arguments);
        if (started.IsError)
        {
            State.IsHotReloading = false;
            Log.Error("Hot Reload is off, because Assetyard couldn't be started: {0}"u8, started.Error);
            return;
        }

        State.Assetyard = started.Value;
    }

    private static void ShowHotReload()
    {
        var options = new UiButtonOptions { IsDisabled = !State.CanHotReload };
        _ = Ui.ToggleButton(
            "Hot Reload"u8,
            ref State.IsHotReloading,
            UiIcon.Bolt,
            options);
    }
}
