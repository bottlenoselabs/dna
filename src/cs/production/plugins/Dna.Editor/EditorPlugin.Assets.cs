// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int FramesBetweenAssetReads = 60;
    private const int AssetPathCapacity = 1024;
    private const float AssetStateColumnWidth = 96;
    private const float AssetTimeColumnWidth = 144;

    private static ReadOnlySpan<byte> AssetListPath => ".assets"u8;

    private static bool CreateAssets()
    {
        State.AssetSearch = StringFixed.Create(Memory.Allocator, SearchCapacity);
        State.OpenAsset = StringFixed.Create(Memory.Allocator, AssetPathCapacity);
        State.FramesUntilAssetRead = 0;
        State.FailedAssetCount = 0;
        State.IsOnlyFailedAssets = false;
        return State.AssetSearch.IsAlive && State.OpenAsset.IsAlive;
    }

    private static void DestroyAssets()
    {
        State.AssetSearch.Destroy();
        State.AssetSearch = default;
        State.OpenAsset.Destroy();
        State.OpenAsset = default;
        Memory.Allocator.Free(State.AssetList);
        State.AssetList = default;
    }

    private static void ReadAssetsNowAndThen()
    {
        if (!State.Windows[EditorState.AssetsWindow].IsOpen)
        {
            State.FramesUntilAssetRead = 0;
            return;
        }

        if (State.FramesUntilAssetRead > 0)
        {
            State.FramesUntilAssetRead--;
            return;
        }

        State.FramesUntilAssetRead = FramesBetweenAssetReads;
        ReadAssets();
    }

    private static void ReadAssets()
    {
        Memory.Allocator.Free(State.AssetList);
        State.AssetList = default;
        State.FailedAssetCount = 0;
        State.HasRawAssets = Files.HasRawAssets();
        if (!State.HasRawAssets || !Files.Exists(FileFolder.Assets, AssetListPath))
        {
            return;
        }

        var file = Files.Open(FileFolder.Assets, AssetListPath);
        var read = file.ReadAll(Memory.Allocator, out State.AssetList);
        file.Close();
        if (read.IsError)
        {
            Log.Error("The list of assets couldn't be read: {0}"u8, read.Error);
            return;
        }

        ReadOnlySpan<byte> list = State.AssetList.Bytes;
        while (!list.IsEmpty)
        {
            var asset = ReadAsset(TakeUntil((byte)'\n', ref list));
            State.FailedAssetCount += asset.Problems.IsEmpty ? 0 : 1;
        }
    }

    private static ListedAsset ReadAsset(ReadOnlySpan<byte> line)
    {
        var rawPath = TakeUntil((byte)'\t', ref line);
        var cookedPath = TakeUntil((byte)'\t', ref line);
        _ = TryReadNumber(TakeUntil((byte)'\t', ref line), out var rawBytes);
        _ = TryReadNumber(TakeUntil((byte)'\t', ref line), out var cookedBytes);
        var cookedTime = TakeUntil((byte)'\t', ref line);
        return new ListedAsset
        {
            RawPath = rawPath,
            CookedPath = cookedPath,
            RawBytes = rawBytes,
            CookedBytes = cookedBytes,
            CookedTime = cookedTime,
            Problems = line
        };
    }

    private static void ShowAssets()
    {
        if (!State.HasRawAssets)
        {
            Ui.Text("Only a game that's built has raw assets, not a published one"u8);
            return;
        }

        ShowHotReload();
        if (State.AssetList.IsEmpty)
        {
            Ui.Text("Cook the game's assets, with Hot Reload or Assetyard, to see them here"u8);
            return;
        }

        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Failed"u8,
            ref State.IsOnlyFailedAssets,
            UiIcon.Error);
        Ui.Badge(State.FailedAssetCount, UiBadgeStatus.Error);
        var searchOptions = new UiTextFieldOptions
        {
            Placeholder = "Filter"u8,
            Icon = UiIcon.Filter
        };
        _ = Ui.TextField(
            "##Filter"u8,
            ref State.AssetSearch,
            searchOptions);
        ShowAssetTable();
    }

    private static void ShowAssetTable()
    {
        Ui.BeginTable();
        Ui.TableColumn("ASSET"u8);
        Ui.TableColumn("STATE"u8, AssetStateColumnWidth);
        Ui.TableColumnNumber("RAW"u8, BytesColumnWidth);
        Ui.TableColumnNumber("COOKED"u8, BytesColumnWidth);
        Ui.TableColumnNumber("COOKED AT"u8, AssetTimeColumnWidth);
        var search = State.AssetSearch.AsUtf8();
        ReadOnlySpan<byte> list = State.AssetList.Bytes;
        while (!list.IsEmpty)
        {
            var asset = ReadAsset(TakeUntil((byte)'\n', ref list));
            var isFound = search.IsEmpty || ContainsIgnoringCase(asset.RawPath, search) || ContainsIgnoringCase(asset.CookedPath, search);
            if (isFound && (!State.IsOnlyFailedAssets || !asset.Problems.IsEmpty))
            {
                ShowAsset(asset);
            }
        }

        Ui.EndTable();
    }

    private static void ShowAsset(in ListedAsset asset)
    {
        var wasOpen = State.OpenAsset.AsUtf8().SequenceEqual(asset.RawPath);
        var isOpen = wasOpen;
        Ui.TableRow(asset.RawPath, ref isOpen);
        Ui.TableCell(asset.RawPath, GetAssetIcon(asset.CookedPath));
        var isFailed = !asset.Problems.IsEmpty;
        Ui.TableCell(isFailed ? "Failed"u8 : "Cooked"u8, isFailed ? UiIcon.Error : UiIcon.Success);
        ShowBytes(asset.RawBytes);
        ShowBytes(asset.CookedBytes);
        Ui.TableCell(asset.CookedTime);
        if (isOpen)
        {
            ShowAssetDetail(asset);
        }

        if (isOpen != wasOpen)
        {
            State.OpenAsset.Clear();
            _ = State.OpenAsset.Append(isOpen ? asset.RawPath : default);
        }
    }

    private static void ShowAssetDetail(in ListedAsset asset)
    {
        Ui.BeginTableDetail();
        var problems = asset.Problems;
        while (!problems.IsEmpty)
        {
            Ui.TextWrapped(TakeUntil((byte)'\t', ref problems));
        }

        if (!asset.CookedTime.IsEmpty)
        {
            Ui.Text(asset.Problems.IsEmpty ? "The game loads {0}"u8 : "The game still loads {0} from before"u8, asset.CookedPath);
        }

        Ui.EndTableDetail();
    }

    private static UiIcon GetAssetIcon(ReadOnlySpan<byte> cookedPath)
    {
        if (cookedPath.EndsWith(".texture"u8))
        {
            return UiIcon.Texture;
        }

        if (cookedPath.EndsWith(".shader"u8))
        {
            return UiIcon.Script;
        }

        if (cookedPath.EndsWith(".clip2d"u8))
        {
            return UiIcon.Keyframe;
        }

        return cookedPath.EndsWith(".map2d"u8) ? UiIcon.Grid : UiIcon.File;
    }
}
