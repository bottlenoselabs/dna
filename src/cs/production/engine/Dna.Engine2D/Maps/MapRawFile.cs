// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal static class MapRawFile
{
    private const int TextCapacity = 4096;
    private const int MostBytesOfASymbol = 3;

    public static Result Save(ref Map map)
    {
        return Save(ref map, false);
    }

    public static Result SaveOver(ref Map map)
    {
        return Save(ref map, true);
    }

    public static bool HasChanged(in Map map)
    {
        var path = StringDynamic.Create(Memory.Allocator);
        _ = path.Append(map.Path) && path.Append(".json"u8);
        var file = Files.Open(FileFolder.RawAssets, path.AsUtf8());
        path.Destroy();
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return true;
        }

        var hash = FileHash.Create(block.Bytes);
        Memory.Allocator.Free(block);
        return hash != map.RawHash;
    }

    private static Result Save(ref Map map, bool isReplacingChanges)
    {
        if (Game.IsReplaying)
        {
            return Result.Success;
        }

        var path = StringDynamic.Create(Memory.Allocator);
        var isWhole = path.Append(map.Path) && path.Append(".json"u8);
        var result = isWhole ? SaveTo(path.AsUtf8(), ref map, isReplacingChanges) : CreateMemoryError();
        path.Destroy();
        return result.IsError ? result.Error : Result.Success;
    }

    private static Result SaveTo(
        ReadOnlySpan<byte> path,
        ref Map map,
        bool isReplacingChanges)
    {
        var file = Files.Open(FileFolder.RawAssets, path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        if (!isReplacingChanges && FileHash.Create(block.Bytes) != map.RawHash)
        {
            Memory.Allocator.Free(block);
            return Error.Create(ErrorCode.FileChanged, "The raw map '{0}' changed since the game read it, so it wasn't saved."u8, path);
        }

        var withRows = StringDynamic.Create(Memory.Allocator, TextCapacity);
        var text = StringDynamic.Create(Memory.Allocator, TextCapacity);
        var result = WriteRows(
            block.Bytes,
            path,
            map,
            withRows);
        if (!result.IsError)
        {
            result = WriteEntities(
                withRows.AsUtf8(),
                path,
                map,
                text);
        }

        withRows.Destroy();
        Memory.Allocator.Free(block);
        if (!result.IsError)
        {
            result = Files.Replace(FileFolder.RawAssets, path, text.AsUtf8());
        }

        if (!result.IsError)
        {
            map.RawHash = FileHash.Create(text.AsUtf8());
        }

        text.Destroy();
        return result.IsError ? result.Error : Result.Success;
    }

    private static Result WriteRows(
        ReadOnlySpan<byte> raw,
        ReadOnlySpan<byte> path,
        in Map map,
        StringDynamic text)
    {
        var isFound = RawJson.TryFindProperty(
            raw,
            "\"rows\""u8,
            (byte)'[',
            out var start,
            out var end);
        if (!isFound || start == end)
        {
            return Error.Create(ErrorCode.FileDamaged, "The raw map '{0}' isn't a JSON object with its rows in a list, so it wasn't saved."u8, path);
        }

        var newLine = raw.IndexOf("\r\n"u8) >= 0 ? "\r\n"u8 : "\n"u8;
        var isWhole = text.Append(raw[..start]) && text.Append("["u8);
        for (var row = map.RowCount - 1; row >= 0; row--)
        {
            isWhole &= text.Append(newLine) && text.Append("    \""u8);
            isWhole &= WriteRow(map, row, text);
            isWhole &= text.Append(row > 0 ? "\","u8 : "\""u8);
        }

        isWhole &= text.Append(newLine) && text.Append("  ]"u8) && text.Append(raw[end..]);
        return isWhole ? Result.Success : CreateMemoryError();
    }

    private static Result WriteEntities(
        ReadOnlySpan<byte> raw,
        ReadOnlySpan<byte> path,
        in Map map,
        StringDynamic text)
    {
        var isFound = RawJson.TryFindProperty(
            raw,
            "\"entities\""u8,
            (byte)'[',
            out var start,
            out var end);
        if (!isFound)
        {
            return Error.Create(ErrorCode.FileDamaged, "The raw map '{0}' has entities that aren't a list, so it wasn't saved."u8, path);
        }

        var isMissing = start == end;
        if (isMissing && map.Entities.IsEmpty)
        {
            return text.Append(raw) ? Result.Success : CreateMemoryError();
        }

        var newLine = raw.IndexOf("\r\n"u8) >= 0 ? "\r\n"u8 : "\n"u8;
        var isWhole = text.Append(raw[..start]);
        if (isMissing)
        {
            isWhole &= text.Append(","u8) && text.Append(newLine) && text.Append("  \"entities\": "u8);
        }

        isWhole &= text.Append("["u8);
        for (var i = 0; i < map.Entities.Length; i++)
        {
            isWhole &= text.Append(i > 0 ? ","u8 : default) && text.Append(newLine);
            isWhole &= WriteEntity(map, map.Entities[i], text);
        }

        if (!map.Entities.IsEmpty)
        {
            isWhole &= text.Append(newLine) && text.Append("  "u8);
        }

        isWhole &= text.Append("]"u8) && text.Append(raw[end..]);
        return isWhole ? Result.Success : CreateMemoryError();
    }

    private static bool WriteEntity(
        in Map map,
        in MapEntity entity,
        StringDynamic text)
    {
        return text.Append("    { \"kind\": "u8)
            && RawJson.WriteText(map.GetKindName(entity.Kind), text)
            && text.Append(", \"x\": "u8)
            && text.Append(entity.Position.X)
            && text.Append(", \"y\": "u8)
            && text.Append(entity.Position.Y)
            && text.Append(" }"u8);
    }

    private static bool WriteRow(
        in Map map,
        int row,
        StringDynamic text)
    {
        Span<byte> bytes = stackalloc byte[MostBytesOfASymbol];
        var isWhole = true;
        for (var column = 0; column < map.ColumnCount; column++)
        {
            var tile = map.GetTile(column, row);
            var symbol = tile == 0 ? ' ' : (char)map.GetSymbol(tile);
            var byteCount = Encode(symbol, bytes);
            isWhole &= RawJson.WriteCharacters(bytes[..byteCount], text);
        }

        return isWhole;
    }

    private static int Encode(char symbol, Span<byte> bytes)
    {
        const int continuationBits = 6;
        const int continuationMask = 0x3F;
        const int continuationStart = 0x80;
        var last = (byte)(continuationStart | (symbol & continuationMask));
        if (symbol < 0x80)
        {
            bytes[0] = (byte)symbol;
            return 1;
        }

        if (symbol < 0x800)
        {
            bytes[0] = (byte)(0xC0 | (symbol >> continuationBits));
            bytes[1] = last;
            return 2;
        }

        bytes[0] = (byte)(0xE0 | (symbol >> (2 * continuationBits)));
        bytes[1] = (byte)(continuationStart | ((symbol >> continuationBits) & continuationMask));
        bytes[2] = last;
        return 3;
    }

    private static Error CreateMemoryError()
    {
        return new Error(ErrorCode.OutOfMemory, "There's no memory to save a map."u8);
    }
}
