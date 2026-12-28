// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Games.ArenaOS.Editor;

internal static class ArenaFile
{
    private const int HeaderBytes = sizeof(ulong) + sizeof(long);

    private static ReadOnlySpan<byte> Path => "arena.world"u8;

    private static bool IsKept => Game.HasWindow && !Game.IsRecordingOrReplaying;

    public static Result Write(World world, in GameClock clock)
    {
        if (!IsKept)
        {
            return Result.Success;
        }

        Span<byte> header = stackalloc byte[HeaderBytes];
        BinaryPrimitives.WriteUInt64LittleEndian(header, world.Get<Map>().GetHash());
        BinaryPrimitives.WriteInt64LittleEndian(header[sizeof(ulong)..], clock.StepCount);
        var bytes = ArrayDynamic.Create<byte>(Memory.Allocator);
        _ = bytes.AddRange(header);
        world.Write(bytes);
        var replaced = Files.Replace(FileFolder.PlayerData, Path, bytes.AsSpan());
        bytes.Destroy();
        return replaced.IsError ? replaced.Error : Result.Success;
    }

    [EndsRef]
    public static Result Read(World world, ref GameClock clock)
    {
        if (!IsKept)
        {
            return new Error(ErrorCode.NotSupported, "Nothing is loaded without a window, or while the game is recorded or replayed"u8);
        }

        if (!Files.Exists(FileFolder.PlayerData, Path))
        {
            return new Error(ErrorCode.NotFound, "Nothing was saved: use save first"u8);
        }

        var file = Files.Open(FileFolder.PlayerData, Path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        var result = Read(world, block, ref clock);
        Memory.Allocator.Free(block);
        return result.IsError ? result.Error : Result.Success;
    }

    [EndsRef]
    private static Result Read(
        World world,
        MemoryBlock file,
        ref GameClock clock)
    {
        var stepCount = file.Length < HeaderBytes ? -1 : BinaryPrimitives.ReadInt64LittleEndian(file.Bytes[sizeof(ulong)..]);
        if (stepCount < 0)
        {
            return new Error(ErrorCode.FileDamaged, "The saved arena is damaged"u8);
        }

        if (BinaryPrimitives.ReadUInt64LittleEndian(file.Bytes) != world.Get<Map>().GetHash())
        {
            return new Error(ErrorCode.NotSupported, "Another arena was saved, or its map changed since"u8);
        }

        var bytes = ArrayDynamic.Create<byte>(Memory.Allocator);
        _ = bytes.AddRange(file.Bytes[HeaderBytes..]);
        var read = world.Read(bytes);
        bytes.Destroy();
        if (read.IsError)
        {
            return read.Error;
        }

        clock.GoTo(stepCount);
        return Result.Success;
    }
}
