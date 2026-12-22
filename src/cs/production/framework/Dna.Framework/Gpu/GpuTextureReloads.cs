// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuTextureReloads
{
    private static ArrayDynamic<GpuTextureReload> _reloads;
    private static int _cookedCount;
    private static bool _isEnabled;

    public static int ReloadedCount { get; private set; }

    public static void Initialize()
    {
        _isEnabled = Files.HasRawAssets();
        _cookedCount = Files.AssetsCookedCount;
    }

    public static void Shutdown()
    {
        if (_reloads.IsAlive)
        {
            foreach (ref var reload in _reloads.AsSpan())
            {
                Memory.Allocator.Free(reload.Path);
            }

            _reloads.Destroy();
            _reloads = default;
        }

        _isEnabled = false;
    }

    public static void Add(
        GpuTexture texture,
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> bytes)
    {
        if (!_isEnabled)
        {
            return;
        }

        if (!_reloads.IsAlive)
        {
            _reloads = ArrayDynamic.Create<GpuTextureReload>(Memory.Allocator);
        }

        var pathBlock = Memory.Allocator.Allocate(path.Length);
        if (pathBlock.IsEmpty)
        {
            return;
        }

        path.CopyTo(pathBlock.Bytes);
        var reload = new GpuTextureReload
        {
            Texture = texture,
            Path = pathBlock,
            Hash = StringUtf8.GetHash(bytes)
        };
        if (!_reloads.Add(reload))
        {
            Memory.Allocator.Free(pathBlock);
        }
    }

    public static void Poll()
    {
        if (_cookedCount != Files.AssetsCookedCount)
        {
            _cookedCount = Files.AssetsCookedCount;
            Reload();
        }
    }

    public static void Reload()
    {
        if (!_reloads.IsAlive)
        {
            return;
        }

        for (var i = _reloads.Count - 1; i >= 0; i--)
        {
            ref var reload = ref _reloads[i];
            if (!reload.Texture.IsAlive)
            {
                Memory.Allocator.Free(reload.Path);
                _reloads.RemoveAtSwapBack(i);
                continue;
            }

            var opened = Files.OpenWithoutLog(FileFolder.Assets, reload.Path.Bytes);
            if (opened.IsError)
            {
                continue;
            }

            var reader = opened.Value;
            var read = reader.ReadAll(Memory.Allocator, out var block);
            reader.Close();
            if (read.IsError)
            {
                continue;
            }

            Reload(ref reload, block.IsEmpty ? default : block.Bytes);
            Memory.Allocator.Free(block);
        }
    }

    private static void Reload(ref GpuTextureReload reload, ReadOnlySpan<byte> bytes)
    {
        var hash = StringUtf8.GetHash(bytes);
        if (hash == reload.Hash)
        {
            return;
        }

        reload.Hash = hash;
        var path = reload.Path.Bytes;
        var texture = reload.Texture;
        if (!CookedTexture.TryRead(bytes, out var cooked))
        {
            Log.Error("The texture '{0}' changed, but it isn't one that Assetyard cooked, so it keeps the image from before."u8, path);
            return;
        }

        if (cooked.Width != texture.Width || cooked.Height != texture.Height)
        {
            Log.Warning("The texture '{0}' is {1} by {2} pixels now, and a new size needs the game to start again."u8, path, cooked.Width, cooked.Height);
            return;
        }

        GpuBackend.WaitIdle();
        var copied = GpuTexturePixels.Copy(cooked.Pixels, texture);
        if (copied.IsError)
        {
            Log.Error("The texture '{0}' changed, but it couldn't be copied to the GPU: {1}"u8, path, copied.Error);
            return;
        }

        ReloadedCount++;
        Log.Info("The texture '{0}' was reloaded."u8, path);
    }
}
