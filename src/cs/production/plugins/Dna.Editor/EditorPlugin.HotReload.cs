// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static ChildProgram _assetyard;
    private static bool _canHotReload;
    private static bool _isHotReloading;
    private static bool _isAssetyardStopping;

    private static ReadOnlySpan<byte> WatchAssetsPath => "WatchAssets.txt"u8;

    private static void InitializeHotReload()
    {
        _canHotReload = Game.HasWindow && !Game.IsRecordingOrReplaying && Files.Exists(FileFolder.Game, WatchAssetsPath);
        _isHotReloading = _canHotReload;
    }

    private static void StopHotReload()
    {
        _canHotReload = false;
        _isHotReloading = false;
        _isAssetyardStopping = false;
        _assetyard.Destroy();
    }

    private static void UpdateHotReload()
    {
        if (_assetyard.HasEnded(out var exitCode))
        {
            _assetyard.Destroy();
            if (!_isAssetyardStopping)
            {
                _isHotReloading = false;
                Log.Warning("Hot Reload is off, because Assetyard ended with the exit code {0}. Its messages are in the game's terminal"u8, exitCode);
            }

            _isAssetyardStopping = false;
        }

        if (!_isHotReloading && _assetyard.IsAlive && !_isAssetyardStopping)
        {
            _assetyard.CloseInput();
            _isAssetyardStopping = true;
        }

        if (_isHotReloading && !_assetyard.IsAlive)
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
            _isHotReloading = false;
            Log.Error("Hot Reload is off, because WatchAssets.txt couldn't be read: {0}"u8, read.Error);
            return;
        }

        var started = ChildProgram.Create(arguments.Bytes);
        Memory.Allocator.Free(arguments);
        if (started.IsError)
        {
            _isHotReloading = false;
            Log.Error("Hot Reload is off, because Assetyard couldn't be started: {0}"u8, started.Error);
            return;
        }

        _assetyard = started.Value;
    }

    private static void ShowHotReload()
    {
        var options = new UiButtonOptions { IsDisabled = !_canHotReload };
        _ = Ui.ToggleButton(
            "Hot Reload"u8,
            ref _isHotReloading,
            UiIcon.Bolt,
            options);
    }
}
