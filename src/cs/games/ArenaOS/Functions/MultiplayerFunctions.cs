// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class MultiplayerFunctions
{
    public const int MostMessageBytes = 64;

    private const int HeaderBytes = sizeof(int) + sizeof(ulong);

    public static bool TryCreateSession(int stepsPerSecond, out MultiplayerSession session)
    {
        return TryTakeSession(MultiplayerSession.CreateFromCommandLine(CreateOptions(stepsPerSecond)), out session);
    }

    public static bool TryHost(int stepsPerSecond, out MultiplayerSession session)
    {
        return TryTakeSession(MultiplayerSession.CreateHost(CreateOptions(stepsPerSecond), MultiplayerSession.DefaultPort), out session);
    }

    public static bool TryJoin(
        NetworkAddress host,
        int stepsPerSecond,
        out MultiplayerSession session)
    {
        return TryTakeSession(MultiplayerSession.CreateClient(CreateOptions(stepsPerSecond), host), out session);
    }

    public static void PlayStep(
        MultiplayerSession session,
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

    public static void SendWorld(MultiplayerSession session, World world)
    {
        Span<byte> header = stackalloc byte[HeaderBytes];
        BinaryPrimitives.WriteInt32LittleEndian(header, (int)world.Get<MapAssets>().Name);
        BinaryPrimitives.WriteUInt64LittleEndian(header[sizeof(int)..], world.Get<Map>().GetHash());
        var bytes = ArrayBounded.Create<byte>(Memory.Allocator, HeaderBytes + world.CountBytes());
        _ = bytes.AddRange(header);
        world.Write(bytes);
        session.SendWorld(world, bytes.AsSpan());
        bytes.Destroy();
    }

    public static bool TryReadHeader(
        ReadOnlySpan<byte> bytes,
        out MapName mapName,
        out ulong mapHash)
    {
        mapName = default;
        mapHash = 0;
        if (bytes.Length <= HeaderBytes)
        {
            return false;
        }

        mapName = (MapName)BinaryPrimitives.ReadInt32LittleEndian(bytes);
        mapHash = BinaryPrimitives.ReadUInt64LittleEndian(bytes[sizeof(int)..]);
        return mapName is MapName.Hills or MapName.Towers;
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

        var read = world.Read(bytes[HeaderBytes..]);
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

    public static void WriteMessage(MultiplayerSession session, StringBounded message)
    {
        if (session.Status != MultiplayerStatus.Ended)
        {
            _ = message.AppendFormat("Waiting for the host at {0}"u8, session.Host);
        }
        else if (session.EndReason == MultiplayerEndReason.NoAnswer)
        {
            _ = message.AppendFormat("The host at {0} doesn't answer"u8, session.Host);
        }
        else
        {
            _ = message.Append(GetMessage(session.EndReason));
        }
    }

    private static StringSpan GetMessage(MultiplayerEndReason reason)
    {
        return reason switch
        {
            MultiplayerEndReason.Left => "The host ended the match"u8,
            MultiplayerEndReason.LostConnection => "The connection to the host was lost"u8,
            MultiplayerEndReason.OtherVersion => "The host has another version of the game"u8,
            MultiplayerEndReason.HostIsFull => "The match is full"u8,
            MultiplayerEndReason.Desynced => "This game no longer matched the host's"u8,
            MultiplayerEndReason.TooSlow => "This computer is too slow for the match"u8,
            MultiplayerEndReason.WorldTooBig => "The match is too big to send"u8,
            _ => "The host's map couldn't be read"u8
        };
    }

    private static bool TryTakeSession(in Result<MultiplayerSession> created, out MultiplayerSession session)
    {
        if (created.TryGetValue(out session))
        {
            return true;
        }

        Log.Error("The match couldn't be hosted or joined: {0}"u8, created.Error);
        return false;
    }

    private static MultiplayerOptions CreateOptions(int stepsPerSecond)
    {
        return new MultiplayerOptions
        {
            Version = GameBuild.Version,
            PlayerCount = PlayerFunctions.MostPlayers,
            InputBytes = ControlsFunctions.Bytes,
            StepsPerSecond = stepsPerSecond
        };
    }
}
