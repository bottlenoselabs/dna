// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct MultiplayerSession
{
    public const ushort DefaultPort = 36210;

    private const int MostPacketsAtOnce = 512;

    private MultiplayerRules _rules;
    private MultiplayerKey _key;
    private MultiplayerHost _host;
    private MultiplayerGuest _guest;
    private UdpSocket _socket;

    public MultiplayerRole Role { get; private set; }

    public readonly bool IsAlive => Role != MultiplayerRole.None;

    public readonly int Player => Role == MultiplayerRole.Guest ? _guest.Player : 0;

    public readonly ushort Port => _socket.Port;

    public readonly MultiplayerEnd End => _guest.End;

    public readonly MultiplayerStatus Status => Role == MultiplayerRole.Host ? MultiplayerStatus.Playing : _guest.Status;

    public readonly bool IsStateHashWanted => Role == MultiplayerRole.Host ? _host.GuestCount > 0 : _guest.IsStateHashWanted;

    public static Result CreateFromCommandLine(in MultiplayerOptions options, out MultiplayerSession session)
    {
        session = default;
        if (Game.IsHosting)
        {
            return CreateHost(options, Game.HostPort, out session);
        }

        return Game.HostToJoin.IsNone ? Result.Success : CreateGuest(options, Game.HostToJoin, out session);
    }

    public static Result CreateHost(
        in MultiplayerOptions options,
        ushort port,
        out MultiplayerSession session)
    {
        var created = Create(options, port, out session);
        if (created.IsError)
        {
            return created.Error;
        }

        session.Role = MultiplayerRole.Host;
        session._host = MultiplayerHost.Create(session._rules, session._key);
        Log.Info("Hosting a match on UDP port {0}."u8, session._socket.Port);
        return Result.Success;
    }

    public static Result CreateGuest(
        in MultiplayerOptions options,
        NetworkAddress host,
        out MultiplayerSession session)
    {
        var created = Create(options, 0, out session);
        if (created.IsError)
        {
            return created.Error;
        }

        session.Role = MultiplayerRole.Guest;
        session._guest = MultiplayerGuest.Create(session._rules, host, session._key.First);
        Log.Info("Joining the match of {0}."u8, host);
        return Result.Success;
    }

    public void Receive(TimeSpan elapsedTime, ref GameClock clock)
    {
        if (!IsAlive)
        {
            return;
        }

        _host.Now += elapsedTime;
        _guest.Now += elapsedTime;
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        for (var i = 0; i < MostPacketsAtOnce && _socket.TryReceive(packet, out var from, out var packetBytes); i++)
        {
            if (Role == MultiplayerRole.Host)
            {
                _host.Receive(from, packet[..packetBytes]);
            }
            else
            {
                _guest.Receive(from, packet[..packetBytes]);
            }
        }

        if (Role == MultiplayerRole.Host)
        {
            _host.RemoveLost();
            return;
        }

        _guest.LeaveIfLost();
        for (var extra = _guest.TakeExtraStepCount(); extra > 0; extra--)
        {
            clock.StepOnce();
        }
    }

    public bool TryTakeWorld(out ArrayDynamic<byte> world)
    {
        world = default;
        return Role == MultiplayerRole.Guest && _guest.TryTakeWorld(out world);
    }

    public void ChangeWorld()
    {
        if (Role == MultiplayerRole.Host)
        {
            _host.ChangeWorld();
        }
    }

    public bool IsWorldWanted(World world)
    {
        return Role == MultiplayerRole.Host && _host.GuestCount > 0 && _host.IsWorldWanted(GetStateHash(world));
    }

    public void SendWorld(World world, ReadOnlySpan<byte> bytes)
    {
        if (Role == MultiplayerRole.Host)
        {
            _host.SendWorld(bytes, GetStateHash(world));
        }
    }

    public bool TryStep(ref GameClock clock)
    {
        if (Role != MultiplayerRole.Guest || _guest.CanStep)
        {
            return clock.TryStep();
        }

        clock.DropLateSteps();
        return false;
    }

    public void PlayStep(ReadOnlySpan<byte> input, out MultiplayerStep step)
    {
        step = default;
        if (!IsAlive || input.Length != _rules.InputBytes)
        {
            Checks.Fail("A step was played with an input of {0} bytes in a match whose inputs have {1}."u8, input.Length, _rules.InputBytes);
            return;
        }

        if (Role == MultiplayerRole.Host)
        {
            _host.PlayStep(input, out step);
        }
        else
        {
            _guest.PlayStep(input, out step);
        }
    }

    public void SetStateHash(World world)
    {
        if (Role == MultiplayerRole.Host)
        {
            _host.SetStateHash(GetStateHash(world));
        }
        else if (Role == MultiplayerRole.Guest)
        {
            _guest.SetStateHash(GetStateHash(world));
        }
    }

    public void Send()
    {
        if (Role == MultiplayerRole.Host)
        {
            _host.Send();
            SendPackets(ref _host.Outbox);
        }
        else if (Role == MultiplayerRole.Guest)
        {
            _guest.Send();
            SendPackets(ref _guest.Outbox);
        }
    }

    public void Leave(MultiplayerEnd reason)
    {
        if (Role == MultiplayerRole.Host)
        {
            _host.RemoveAll(reason);
            SendPackets(ref _host.Outbox);
        }
        else if (Role == MultiplayerRole.Guest)
        {
            _guest.Leave(reason);
            SendPackets(ref _guest.Outbox);
        }
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        Leave(MultiplayerEnd.Left);
        _host.Destroy();
        _guest.Destroy();
        _socket.Destroy();
        Game.IsMultiplayer = false;
        this = default;
    }

    private static Result Create(
        in MultiplayerOptions options,
        ushort port,
        out MultiplayerSession session)
    {
        session = default;
        var checkedOptions = MultiplayerRules.Create(options, out var rules);
        if (checkedOptions.IsError)
        {
            return checkedOptions.Error;
        }

        if (!MultiplayerKey.TryCreate(out var key))
        {
            return new Error(ErrorCode.NativeFunctionFailed, "The operating system gave no random numbers for the match."u8);
        }

        var socket = UdpSocket.Create(port);
        if (socket.IsError)
        {
            return socket.Error;
        }

        session._rules = rules;
        session._key = key;
        session._socket = socket.Value;
        Game.IsMultiplayer = true;
        return Result.Success;
    }

    private static ulong GetStateHash(World world)
    {
        Profiler.Begin("State hash"u8);
        var stateHash = world.GetStateHash();
        Profiler.End();
        return stateHash;
    }

    private readonly void SendPackets(ref MultiplayerOutbox outbox)
    {
        for (var i = 0; i < outbox.Count; i++)
        {
            ref readonly var packet = ref outbox.Get(i);
            _ = _socket.Send(packet.To, packet.Bytes[..packet.Length]);
        }

        outbox.Clear();
    }
}
