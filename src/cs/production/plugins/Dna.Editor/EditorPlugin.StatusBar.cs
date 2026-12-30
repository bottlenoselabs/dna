// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private static readonly TimeSpan ReloadShownTime = TimeSpan.FromTicks(TimeSpan.TicksPerSecond * 5);

    private static bool IsReloadShown => State.FirstNewReload <= State.ReloadCount && Ui.State.Time - State.LastReloadTime < ReloadShownTime;

    private static void InitializeReloads()
    {
        State.ReloadCount = Assets.ReloadCount;
        State.FirstNewReload = State.ReloadCount + 1;
        State.LastReloadTime = default;
    }

    private static void NoticeReloads()
    {
        var count = Assets.ReloadCount;
        if (count == State.ReloadCount)
        {
            return;
        }

        State.FirstNewReload = State.ReloadCount + 1;
        State.ReloadCount = count;
        State.LastReloadTime = Ui.State.Time;
        State.FramesUntilAssetRead = 0;
    }

    private static void ShowStatusBar()
    {
        StudioUi.BeginStatusBar();
        ShowHotReload();
        StudioUi.EndStatusBar();
    }

    private static void ShowHotReload()
    {
        State.Label.Clear();
        WriteHotReloadStatus(out var icon, out var iconColor);
        if (!StudioUi.BeginPopover(
            "Hot Reload"u8,
            State.Label,
            icon,
            iconColor))
        {
            return;
        }

        if (State.CanHotReload)
        {
            _ = StudioUi.Checkbox("Hot Reload"u8, ref State.IsHotReloading);
        }
        else
        {
            StudioUi.Text("Not for a game without its raw files, or that records or replays its input"u8);
        }

        ShowReloadFailures();
        ShowReloads();
        StudioUi.EndPopover();
    }

    private static void WriteHotReloadStatus(out UiIcon icon, out Vector4 iconColor)
    {
        ref readonly var colors = ref Ui.Settings.Colors;
        ref var label = ref State.Label;
        if (State.CodeState == CodeState.Failed)
        {
            icon = UiIcon.Error;
            iconColor = colors.Error;
            _ = label.Append("Code failed"u8);
        }
        else if (State.FailedAssetCount > 0)
        {
            icon = UiIcon.Error;
            iconColor = colors.Error;
            _ = label.AppendFormat("{0} failed to reload"u8, State.FailedAssetCount);
        }
        else if (State.CodeState == CodeState.Building)
        {
            icon = UiIcon.Refresh;
            iconColor = colors.TextMuted;
            _ = label.Append("Building code"u8);
        }
        else if (State.CodeState == CodeState.Unchanged)
        {
            icon = UiIcon.Warning;
            iconColor = colors.Warning;
            _ = label.Append("No change: may need a full build"u8);
        }
        else if (IsReloadShown)
        {
            icon = UiIcon.Success;
            iconColor = colors.Success;
            WriteNewReloads(ref label);
        }
        else
        {
            icon = UiIcon.Bolt;
            iconColor = State.IsHotReloading ? colors.Success : colors.TextMuted;
            _ = label.Append(State.IsHotReloading ? "Hot Reload on"u8 : "Hot Reload off"u8);
        }
    }

    private static void WriteNewReloads(ref StringBounded label)
    {
        var count = State.ReloadCount - State.FirstNewReload + 1;
        if (count > 1)
        {
            _ = label.AppendFormat("Reloaded {0} assets"u8, count);
            return;
        }

        _ = Assets.TryGetReload(State.ReloadCount, out var reload);
        _ = label.AppendFormat("Reloaded {0}"u8, FindReloadedPath(reload));
    }

    private static void ShowReloadFailures()
    {
        if (State.CodeState == CodeState.Failed)
        {
            StudioUi.Text("Code failed"u8);
            StudioUi.SameLine();
            if (StudioUi.Button("Show##Code"u8))
            {
                State.IsShowingErrors = true;
                OpenWindow(EditorState.DiagnosticsWindow);
            }
        }

        if (State.FailedAssetCount > 0)
        {
            StudioUi.Text("{0} failed to reload"u8, State.FailedAssetCount);
            StudioUi.SameLine();
            if (StudioUi.Button("Show##Assets"u8))
            {
                State.IsOnlyFailedAssets = true;
                OpenWindow(EditorState.AssetsWindow);
            }
        }
    }

    private static void ShowReloads()
    {
        for (var number = State.ReloadCount; Assets.TryGetReload(number, out var reload); number--)
        {
            StudioUi.Text("{0:HH:mm:ss}  {1}"u8, reload.Time, FindReloadedPath(reload));
        }
    }

    internal static StringSpan FindReloadedPath(in AssetReload reload)
    {
        ReadOnlySpan<byte> list = State.AssetList.Bytes;
        while (!list.IsEmpty)
        {
            var asset = ReadAsset(TakeUntil((byte)'\n', ref list));
            if (Utf8.GetHashIgnoringCase(asset.CookedPath.AsUtf8()) == reload.PathHash)
            {
                return asset.RawPath;
            }
        }

        return "an asset"u8;
    }

    private static bool IsNewlyReloaded(StringSpan cookedPath)
    {
        if (!IsReloadShown)
        {
            return false;
        }

        var hash = Utf8.GetHashIgnoringCase(cookedPath.AsUtf8());
        for (var number = State.ReloadCount; number >= State.FirstNewReload; number--)
        {
            if (Assets.TryGetReload(number, out var reload) && reload.PathHash == hash)
            {
                return true;
            }
        }

        return false;
    }
}
