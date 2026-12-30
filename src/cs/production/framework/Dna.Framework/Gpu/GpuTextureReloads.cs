// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class GpuTextureReloads
{
    private static GpuReloadList _reloads;
    private static int _assetChangeCount;
    private static bool _isEnabled;

    public static int ReloadedCount { get; private set; }

    public static void Initialize()
    {
        _isEnabled = Assets.HasRaw();
        _assetChangeCount = HotReload.AssetChangeCount;
    }

    public static void Shutdown()
    {
        var block = _reloads.TakeAll();
        while (!block.IsEmpty)
        {
            var next = block.GetRef<GpuTextureReload>(0).Next;
            Free(block);
            block = next;
        }

        _isEnabled = false;
    }

    public static void Add(
        GpuTexture texture,
        StringSpan path,
        ReadOnlySpan<byte> bytes)
    {
        if (!_isEnabled)
        {
            return;
        }

        var block = Memory.Allocator.Allocate<GpuTextureReload>(1);
        ref var reload = ref block.GetRef<GpuTextureReload>(0);
        reload.Texture = texture;
        reload.Path = Memory.Allocator.Allocate(path.Length);
        reload.Hash = Utf8.GetHash(bytes);
        path.AsUtf8().CopyTo(reload.Path.Bytes);
        _reloads.Add(block, ref reload.Next);
    }

    public static void Poll()
    {
        if (_assetChangeCount != HotReload.AssetChangeCount)
        {
            _assetChangeCount = HotReload.AssetChangeCount;
            Reload();
        }
    }

    public static void Reload()
    {
        var block = _reloads.TakeAll();
        while (!block.IsEmpty)
        {
            ref var reload = ref block.GetRef<GpuTextureReload>(0);
            var next = reload.Next;
            if (reload.Texture.IsAlive)
            {
                Reload(ref reload);
                _reloads.Add(block, ref reload.Next);
            }
            else
            {
                Free(block);
            }

            block = next;
        }
    }

    private static void Free(MemoryBlock block)
    {
        Memory.Allocator.Free(block.GetRef<GpuTextureReload>(0).Path);
        Memory.Allocator.Free(block);
    }

    private static void Reload(ref GpuTextureReload reload)
    {
        var opened = Assets.OpenWithoutLog(reload.Path.Bytes);
        if (opened.IsError)
        {
            return;
        }

        var reader = opened.Value;
        var read = reader.ReadAll(Memory.Allocator, out var block);
        reader.Close();
        if (!read.IsError)
        {
            Reload(ref reload, block.IsEmpty ? default : block.Bytes);
            Memory.Allocator.Free(block);
        }
    }

    private static void Reload(ref GpuTextureReload reload, ReadOnlySpan<byte> bytes)
    {
        var hash = Utf8.GetHash(bytes);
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
        HotReload.PushEvent(new HotReloadEvent(HotReloadEventType.AssetReloaded, path));
    }
}
