// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int FramesBetweenAssetReads = 60;
    private const int AssetPathCapacity = 1024;
    private const float AssetStateColumnWidth = 96;
    private const float AssetTimeColumnWidth = 144;

    private static StringSpan AssetListPath => GpuDevice.Api switch
    {
        GpuApi.Metal => ".metal.assets"u8,
        GpuApi.Vulkan => ".vulkan.assets"u8,
        GpuApi.WebGpu => ".webgpu.assets"u8,
        _ => ".none.assets"u8
    };

    private static bool CreateAssets()
    {
        State.AssetSearch = StringBounded.Create(Memory.Allocator, SearchCapacity);
        State.OpenAsset = StringBounded.Create(Memory.Allocator, AssetPathCapacity);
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
        State.HasRawAssets = Assets.HasRaw();
        if (!State.HasRawAssets || !Assets.Exists(AssetListPath))
        {
            return;
        }

        var file = Assets.Open(AssetListPath);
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
        _ = TakeUntil((byte)'\t', ref line);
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
            StudioUi.Text("This game has no raw assets, or it's published without them"u8);
            return;
        }

        if (State.AssetList.IsEmpty)
        {
            StudioUi.Text("Cook the game's assets, with Hot Reload or Assetyard, to see them here"u8);
            return;
        }

        _ = StudioUi.ToggleButton(
            "Failed"u8,
            ref State.IsOnlyFailedAssets,
            UiIcon.Error);
        StudioUi.Badge(State.FailedAssetCount, StudioUiBadgeStatus.Error);
        var searchOptions = new StudioUiTextFieldOptions
        {
            Placeholder = "Filter"u8,
            Icon = UiIcon.Filter
        };
        _ = StudioUi.TextField(
            "##Filter"u8,
            ref State.AssetSearch,
            searchOptions);
        ShowAssetTable();
    }

    private static void ShowAssetTable()
    {
        StudioUi.BeginTable();
        StudioUi.TableColumn("ASSET"u8);
        StudioUi.TableColumn("STATE"u8, AssetStateColumnWidth);
        StudioUi.TableColumnNumber("RAW"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("COOKED"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("COOKED AT"u8, AssetTimeColumnWidth);
        var search = State.AssetSearch.ToStringSpan();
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

        StudioUi.EndTable();
    }

    private static void ShowAsset(in ListedAsset asset)
    {
        var wasOpen = State.OpenAsset.ToStringSpan() == asset.RawPath;
        var isOpen = wasOpen;
        StudioUi.TableRow(asset.RawPath, ref isOpen);
        StudioUi.TableCell(asset.RawPath, GetAssetIcon(asset.CookedPath));
        var isFailed = !asset.Problems.IsEmpty;
        if (isFailed)
        {
            StudioUi.TableCell("Failed"u8, UiIcon.Error);
        }
        else
        {
            StudioUi.TableCell(IsNewlyReloaded(asset.CookedPath) ? "Reloaded"u8 : "Cooked"u8, UiIcon.Success);
        }

        ShowBytes(asset.RawBytes);
        ShowBytes(asset.CookedBytes);
        StudioUi.TableCell(asset.CookedTime);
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
        StudioUi.BeginTableDetail();
        var problems = asset.Problems.AsUtf8();
        while (!problems.IsEmpty)
        {
            StudioUi.TextWrapped(TakeUntil((byte)'\t', ref problems));
        }

        if (!asset.CookedTime.IsEmpty)
        {
            StudioUi.Text(asset.Problems.IsEmpty ? "The game loads {0}"u8 : "The game still loads {0} from before"u8, asset.CookedPath);
        }

        StudioUi.EndTableDetail();
    }

    private static UiIcon GetAssetIcon(StringSpan cookedPath)
    {
        var path = cookedPath.AsUtf8();
        if (path.EndsWith(".texture"u8))
        {
            return UiIcon.Texture;
        }

        if (path.EndsWith(".shader"u8))
        {
            return UiIcon.Script;
        }

        if (path.EndsWith(".clip2d"u8))
        {
            return UiIcon.Keyframe;
        }

        return path.EndsWith(".map2d"u8) ? UiIcon.Grid : UiIcon.File;
    }
}
