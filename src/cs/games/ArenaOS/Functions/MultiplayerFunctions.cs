// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class MultiplayerFunctions
{
    private const int HeaderBytes = sizeof(int) + sizeof(ulong);

    public static bool TryCreateSession(int stepsPerSecond, out MultiplayerSession session)
    {
        var options = new MultiplayerOptions
        {
            Version = GameBuild.Version,
            PlayerCount = PlayerFunctions.MostPlayers,
            InputBytes = ControlsFunctions.Bytes,
            StepsPerSecond = stepsPerSecond
        };
        var created = MultiplayerSession.CreateFromCommandLine(options, out session);
        if (created.IsError)
        {
            Log.Error("The match couldn't be hosted or joined: {0}"u8, created.Error);
        }

        return !created.IsError;
    }

    public static void PlayStep(
        ref MultiplayerSession session,
        World world,
        in Controls localControls)
    {
        Span<byte> input = stackalloc byte[ControlsFunctions.Bytes];
        ControlsFunctions.Write(localControls, input);
        session.PlayStep(input, out var step);
        ref var players = ref world.Get<Players>();
        for (var index = 0; index < PlayerFunctions.MostPlayers; index++)
        {
            players.IsPlaying[index] = step.IsPlaying(index);
            var player = PlayerFunctions.Find(world, index);
            if (player.IsAlive && step.IsPlaying(index))
            {
                player.Get<Controls>() = ControlsFunctions.Read(step.GetInput(index));
            }
        }
    }

    public static void SendWorld(ref MultiplayerSession session, World world)
    {
        Span<byte> header = stackalloc byte[HeaderBytes];
        BinaryPrimitives.WriteInt32LittleEndian(header, (int)world.Get<ArenaAssets>().Name);
        BinaryPrimitives.WriteUInt64LittleEndian(header[sizeof(int)..], world.Get<Map>().GetHash());
        var bytes = ArrayDynamic.Create<byte>(Memory.Allocator);
        _ = bytes.AddRange(header);
        world.Write(bytes);
        session.SendWorld(world, bytes.AsSpan());
        bytes.Destroy();
    }

    public static bool TryReadHeader(
        ReadOnlySpan<byte> bytes,
        out ArenaName arena,
        out ulong mapHash)
    {
        arena = default;
        mapHash = 0;
        if (bytes.Length <= HeaderBytes)
        {
            return false;
        }

        arena = (ArenaName)BinaryPrimitives.ReadInt32LittleEndian(bytes);
        mapHash = BinaryPrimitives.ReadUInt64LittleEndian(bytes[sizeof(int)..]);
        return arena is ArenaName.Hills or ArenaName.Towers;
    }

    [EndsRef]
    public static bool TryReadWorld(
        World world,
        ReadOnlySpan<byte> bytes,
        ulong mapHash,
        int localPlayer)
    {
        if (world.Get<Map>().GetHash() != mapHash)
        {
            Log.Error("The host's map isn't the one in this game, so the match can't be joined."u8);
            return false;
        }

        var worldBytes = ArrayDynamic.Create<byte>(Memory.Allocator);
        _ = worldBytes.AddRange(bytes[HeaderBytes..]);
        var read = world.Read(worldBytes);
        worldBytes.Destroy();
        if (read.IsError)
        {
            Log.Error("The host's world couldn't be read: {0}"u8, read.Error);
            return false;
        }

        world.Get<LocalPlayer>().Index = localPlayer;
        world.Set(default(CameraTarget));
        return true;
    }

    public static void PlayAlone(World world)
    {
        ref var players = ref world.Get<Players>();
        players.IsPlaying = default;
        players.IsPlaying[0] = true;
        world.Get<LocalPlayer>().Index = 0;
    }

    public static ReadOnlySpan<byte> GetMessage(MultiplayerEnd end)
    {
        return end switch
        {
            MultiplayerEnd.Left => "The host ended the match"u8,
            MultiplayerEnd.NoAnswer => "The host doesn't answer"u8,
            MultiplayerEnd.LostConnection => "The connection to the host was lost"u8,
            MultiplayerEnd.OtherVersion => "The host has another version of the game"u8,
            MultiplayerEnd.HostIsFull => "The match is full"u8,
            MultiplayerEnd.Desynced => "This game no longer matched the host's"u8,
            MultiplayerEnd.TooSlow => "This computer is too slow for the match"u8,
            MultiplayerEnd.WorldTooBig => "The match is too big to send"u8,
            _ => "The host's arena couldn't be read"u8
        };
    }
}
