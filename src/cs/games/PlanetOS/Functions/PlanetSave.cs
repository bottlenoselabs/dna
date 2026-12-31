// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class PlanetSave
{
    private const int Version = 1;
    private const int HeaderBytes = sizeof(int);

    private static StringSpan Path => "planet.save"u8;

    [EndsRef]
    public static bool TryRead(World world)
    {
        if (!App.IsPlayerDataKept || App.IsSafeMode || !App.CanQuit)
        {
            return false;
        }

        if (!Files.Exists(FileFolder.PlayerData, Path))
        {
            return true;
        }

        var file = Files.Open(FileFolder.PlayerData, Path);
        var opened = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (opened.IsError)
        {
            Log.Error("The saved planet couldn't be opened, so this one won't be saved: {0}"u8, opened.Error);
            return false;
        }

        var read = Read(world, block.Bytes);
        var isKept = !read.IsError || KeepOld(block.Bytes, read.Error);
        Memory.Allocator.Free(block);
        return isKept;
    }

    public static void Write(World world)
    {
        var bytes = ArrayBounded.Create<byte>(Memory.Allocator, HeaderBytes + world.CountBytes());
        Span<byte> header = stackalloc byte[HeaderBytes];
        BinaryPrimitives.WriteInt32LittleEndian(header, Version);
        _ = bytes.AddRange(header);
        world.Write(bytes);
        var replaced = Files.Replace(FileFolder.PlayerData, Path, bytes.AsSpan());
        bytes.Destroy();
        if (replaced.IsError)
        {
            Log.Error("The planet couldn't be saved: {0}"u8, replaced.Error);
        }
    }

    [EndsRef]
    private static Result Read(World world, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < HeaderBytes || BinaryPrimitives.ReadInt32LittleEndian(bytes) != Version)
        {
            return new Error(ErrorCode.WrongVersion, "It's from another version of the game."u8);
        }

        return world.Read(bytes[HeaderBytes..]);
    }

    private static bool KeepOld(ReadOnlySpan<byte> bytes, Error error)
    {
        StringInline path = default;
        _ = path.Append("planet-old.save"u8);
        for (var number = 2; Files.Exists(FileFolder.PlayerData, path); number++)
        {
            path = default;
            _ = path.AppendFormat("planet-old-{0}.save"u8, number);
        }

        var replaced = Files.Replace(FileFolder.PlayerData, path, bytes);
        if (replaced.IsError)
        {
            Log.Error("The saved planet couldn't be read or kept, so this one won't be saved: {0}"u8, replaced.Error);
            return false;
        }

        Log.Warning("The saved planet couldn't be read, so it's kept as '{0}', and a new one starts: {1}"u8, path, error);
        return true;
    }
}
