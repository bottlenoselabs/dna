// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int FramesBetweenAssetReads = 60;
    private const int AssetPathCapacity = 1024;
    private const float AssetStateColumnWidth = 96;
    private const float AssetTimeColumnWidth = 144;

    private static MemoryBlock _assetList;
    private static StringFixed _assetSearch;
    private static StringFixed _openAsset;
    private static int _framesUntilAssetRead;
    private static int _failedAssetCount;
    private static bool _isOnlyFailedAssets;
    private static bool _hasRawAssets;

    private static ReadOnlySpan<byte> AssetListPath => ".assets"u8;

    private static bool CreateAssets()
    {
        _assetSearch = StringFixed.Create(Memory.Allocator, SearchCapacity);
        _openAsset = StringFixed.Create(Memory.Allocator, AssetPathCapacity);
        _framesUntilAssetRead = 0;
        _failedAssetCount = 0;
        _isOnlyFailedAssets = false;
        return _assetSearch.IsAlive && _openAsset.IsAlive;
    }

    private static void DestroyAssets()
    {
        _assetSearch.Destroy();
        _assetSearch = default;
        _openAsset.Destroy();
        _openAsset = default;
        Memory.Allocator.Free(_assetList);
        _assetList = default;
    }

    private static void ReadAssetsNowAndThen()
    {
        if (!_windows[AssetsWindow].IsOpen)
        {
            _framesUntilAssetRead = 0;
            return;
        }

        if (_framesUntilAssetRead > 0)
        {
            _framesUntilAssetRead--;
            return;
        }

        _framesUntilAssetRead = FramesBetweenAssetReads;
        ReadAssets();
    }

    private static void ReadAssets()
    {
        Memory.Allocator.Free(_assetList);
        _assetList = default;
        _failedAssetCount = 0;
        _hasRawAssets = Files.HasRawAssets();
        if (!_hasRawAssets || !Files.Exists(FileFolder.Assets, AssetListPath))
        {
            return;
        }

        var file = Files.Open(FileFolder.Assets, AssetListPath);
        var read = file.ReadAll(Memory.Allocator, out _assetList);
        file.Close();
        if (read.IsError)
        {
            Log.Error("The list of assets couldn't be read: {0}"u8, read.Error);
            return;
        }

        ReadOnlySpan<byte> list = _assetList.Bytes;
        while (!list.IsEmpty)
        {
            var asset = ReadAsset(TakeUntil((byte)'\n', ref list));
            _failedAssetCount += asset.Problems.IsEmpty ? 0 : 1;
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
        if (!_hasRawAssets)
        {
            Ui.Text("Only a game that's built has raw assets, not a published one"u8);
            return;
        }

        ShowHotReload();
        if (_assetList.IsEmpty)
        {
            Ui.Text("Cook the game's assets, with Hot Reload or Assetyard, to see them here"u8);
            return;
        }

        Ui.SameLine();
        _ = Ui.ToggleButton(
            "Failed"u8,
            ref _isOnlyFailedAssets,
            UiIcon.Error);
        Ui.Badge(_failedAssetCount, UiBadgeStatus.Error);
        var searchOptions = new UiTextFieldOptions
        {
            Placeholder = "Filter"u8,
            Icon = UiIcon.Filter
        };
        _ = Ui.TextField(
            "##Filter"u8,
            ref _assetSearch,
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
        var search = _assetSearch.AsUtf8();
        ReadOnlySpan<byte> list = _assetList.Bytes;
        while (!list.IsEmpty)
        {
            var asset = ReadAsset(TakeUntil((byte)'\n', ref list));
            var isFound = search.IsEmpty || ContainsIgnoringCase(asset.RawPath, search) || ContainsIgnoringCase(asset.CookedPath, search);
            if (isFound && (!_isOnlyFailedAssets || !asset.Problems.IsEmpty))
            {
                ShowAsset(asset);
            }
        }

        Ui.EndTable();
    }

    private static void ShowAsset(in ListedAsset asset)
    {
        var wasOpen = _openAsset.AsUtf8().SequenceEqual(asset.RawPath);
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
            _openAsset.Clear();
            _ = _openAsset.Append(isOpen ? asset.RawPath : default);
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
