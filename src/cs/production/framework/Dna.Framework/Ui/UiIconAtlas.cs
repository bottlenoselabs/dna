// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class UiIconAtlas
{
    private const int HeaderSize = 5 * sizeof(int);
    private const int LargestSide = 4096;

    public static Result Load(ReadOnlySpan<byte> path)
    {
        var opened = Files.OpenWithoutLog(FileFolder.Assets, path);
        if (opened.IsError)
        {
            return opened.Error;
        }

        var file = opened.Value;
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        ref var icons = ref Ui.State.Icons;
        if (!ReadHeader(block.Bytes, ref icons))
        {
            Memory.Allocator.Free(block);
            icons = default;
            return Error.Create(ErrorCode.FileDamaged, "The icons '{0}' aren't an atlas the Ui can draw."u8, path);
        }

        var created = CreateTexture(block.Bytes[HeaderSize..], ref icons);
        Memory.Allocator.Free(block);
        if (created.IsError)
        {
            icons = default;
            return created.Error;
        }

        return Result.Success;
    }

    public static void Unload()
    {
        ref var icons = ref Ui.State.Icons;
        icons.Sampler.Destroy();
        icons.Texture.Destroy();
        icons = default;
    }

    private static bool ReadHeader(ReadOnlySpan<byte> bytes, ref UiIconAtlasState icons)
    {
        if (bytes.Length < HeaderSize)
        {
            return false;
        }

        icons.CellSize = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        icons.ColumnCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        icons.RowCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        icons.IconCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        icons.DistanceRange = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        if (icons.CellSize is < 1 or > LargestSide || icons.ColumnCount is < 1 or > LargestSide || icons.RowCount is < 1 or > LargestSide)
        {
            return false;
        }

        var width = (long)icons.ColumnCount * icons.CellSize;
        var height = (long)icons.RowCount * icons.CellSize;
        var cellCount = icons.ColumnCount * icons.RowCount;
        var isAtlas = width <= LargestSide && height <= LargestSide && bytes.Length == HeaderSize + (width * height * GpuTexture.BytesPerPixel);
        return isAtlas && icons.IconCount >= 1 && icons.IconCount < cellCount && icons.DistanceRange >= 1;
    }

    private static Result CreateTexture(ReadOnlySpan<byte> pixels, ref UiIconAtlasState icons)
    {
        var textureOptions = new GpuTextureOptions
        {
            Width = icons.ColumnCount * icons.CellSize,
            Height = icons.RowCount * icons.CellSize,
            Format = GpuFormat.Rgba8Unorm
        };
        var texture = GpuDevice.CreateTexture(textureOptions);
        if (texture.IsError)
        {
            return texture.Error;
        }

        var sampler = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
        if (sampler.IsError)
        {
            texture.Value.Destroy();
            return sampler.Error;
        }

        var copied = CopyToTexture(pixels, texture.Value);
        if (copied.IsError)
        {
            sampler.Value.Destroy();
            texture.Value.Destroy();
            return copied.Error;
        }

        icons.Texture = texture.Value;
        icons.Sampler = sampler.Value;
        return Result.Success;
    }

    private static Result CopyToTexture(ReadOnlySpan<byte> pixels, GpuTexture texture)
    {
        var createdHeap = GpuDevice.CreateHeap(pixels.Length);
        var createdCommandPool = GpuDevice.CreateCommandPool();
        var createdCompletion = GpuDevice.CreateTimeline();
        var isCreated = createdHeap.TryGetValue(out var heap) & createdCommandPool.TryGetValue(out var commandPool) & createdCompletion.TryGetValue(out var completion);
        if (isCreated)
        {
            pixels.CopyTo(heap.GetSpan<byte>(0, pixels.Length));
            var commands = commandPool.Begin();
            commands.CopyToTexture(heap, 0, texture);
            commands.End();
            GpuDevice.Submit(commands, completion, 1);
            completion.Wait(1);
        }

        completion.Destroy();
        commandPool.Destroy();
        heap.Destroy();
        if (createdHeap.IsError)
        {
            return createdHeap.Error;
        }

        return createdCommandPool.IsError ? createdCommandPool.Error : createdCompletion.ToResult();
    }
}
