// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework;

internal static class UiIconAtlas
{
    private const int HeaderSize = 5 * sizeof(int);

    public static Result Load(StringSpan path)
    {
        var opened = Assets.OpenWithoutLog(path);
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

        var texture = UiAtlas.CreateTexture(
            block.Bytes[HeaderSize..],
            icons.ColumnCount * icons.CellSize,
            icons.RowCount * icons.CellSize);
        Memory.Allocator.Free(block);
        if (texture.IsError)
        {
            icons = default;
            return texture.Error;
        }

        icons.Atlas.Texture = texture.Value;
        return Result.Success;
    }

    public static void Unload()
    {
        ref var icons = ref Ui.State.Icons;
        icons.Atlas.Texture.Destroy();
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
        icons.Atlas.DistanceRange = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        if (icons.CellSize is < 1 or > UiAtlas.LargestSide || icons.ColumnCount is < 1 or > UiAtlas.LargestSide || icons.RowCount is < 1 or > UiAtlas.LargestSide)
        {
            return false;
        }

        icons.Atlas.Size = new Vector2(icons.ColumnCount, icons.RowCount) * icons.CellSize;
        var width = (long)icons.ColumnCount * icons.CellSize;
        var height = (long)icons.RowCount * icons.CellSize;
        var cellCount = icons.ColumnCount * icons.RowCount;
        var isAtlas = width <= UiAtlas.LargestSide && height <= UiAtlas.LargestSide && bytes.Length == HeaderSize + (width * height * GpuTexture.BytesPerPixel);
        return isAtlas && icons.IconCount >= 1 && icons.IconCount < cellCount && icons.Atlas.DistanceRange >= 1;
    }
}
