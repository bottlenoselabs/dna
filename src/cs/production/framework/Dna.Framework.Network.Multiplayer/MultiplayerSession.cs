// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MultiplayerSession
{
    public const ushort DefaultPort = 36210;

    private const int MostPacketsAtOnce = 512;

    private readonly MemoryAllocator _allocator;
    private readonly MultiplayerSessionState* _state;

    private MultiplayerSession(MemoryAllocator allocator, MultiplayerSessionState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public bool IsAlive => _state != null && _allocator.IsAlive;

    public MultiplayerRole Role => IsAlive ? State.Role : MultiplayerRole.None;

    public int Player => Role == MultiplayerRole.Client ? State.Client.Player : 0;

    public ushort Port => IsAlive ? State.Socket.Port : (ushort)0;

    public NetworkAddress Host => Role == MultiplayerRole.Client ? State.Client.Host : default;

    public MultiplayerEndReason EndReason => Role == MultiplayerRole.Client ? State.Client.EndReason : MultiplayerEndReason.None;

    public MultiplayerStatus Status => Role switch
    {
        MultiplayerRole.Host => MultiplayerStatus.Playing,
        MultiplayerRole.Client => State.Client.Status,
        _ => MultiplayerStatus.None
    };

    public bool IsStateHashWanted => Role switch
    {
        MultiplayerRole.Host => State.Host.ClientCount > 0,
        MultiplayerRole.Client => State.Client.IsStateHashWanted,
        _ => false
    };

    public bool IsInputWanted => Role != MultiplayerRole.Client || State.Client.StepKind == MultiplayerStepKind.New;

    private ref MultiplayerSessionState State
    {
        get
        {
            unsafe
            {
                return ref *_state;
            }
        }
    }

    public static Result<MultiplayerSession> CreateFromCommandLine(in MultiplayerOptions options)
    {
        if (Multiplayer.IsHosting)
        {
            return CreateHost(options, Multiplayer.HostPort);
        }

        return Multiplayer.HostToJoin.IsNone ? default(MultiplayerSession) : CreateClient(options, Multiplayer.HostToJoin);
    }

    public static Result<MultiplayerSession> CreateHost(in MultiplayerOptions options, ushort port)
    {
        var created = Create(options, port, out var key);
        if (!created.TryGetValue(out var session))
        {
            return created.Error;
        }

        ref var state = ref session.State;
        state.Role = MultiplayerRole.Host;
        state.Host = MultiplayerHost.Create(state.Rules, key);
        Log.Info("Hosting a match on UDP port {0}."u8, state.Socket.Port);
        return new Result<MultiplayerSession>(session);
    }

    public static Result<MultiplayerSession> CreateClient(in MultiplayerOptions options, NetworkAddress host)
    {
        var created = Create(options, 0, out var key);
        if (!created.TryGetValue(out var session))
        {
            return created.Error;
        }

        ref var state = ref session.State;
        state.Role = MultiplayerRole.Client;
        Multiplayer.IsClient = true;
        var hostAddress = state.Socket.HideIp(host);
        state.Client = MultiplayerClient.Create(state.Rules, hostAddress, key.First);
        state.Confirmed = WorldCopy.Create(Memory.Allocator);
        state.HeardSounds = MultiplayerHeardSounds.Create();
        Log.Info("Joining the match of {0}."u8, hostAddress);
        return new Result<MultiplayerSession>(session);
    }

    [EndsRef]
    public void Receive(TimeSpan elapsedTime, ref StepClock clock)
    {
        if (!IsAlive)
        {
            return;
        }

        State.Socket.Now += elapsedTime;
        State.Host.Now += elapsedTime;
        State.Client.Now += elapsedTime;
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        for (var i = 0; i < MostPacketsAtOnce && State.Socket.TryReceive(packet, out var from, out var packetBytes); i++)
        {
            if (Role == MultiplayerRole.Host)
            {
                State.Host.Receive(from, packet[..packetBytes]);
            }
            else
            {
                State.Client.Receive(from, packet[..packetBytes]);
            }
        }

        if (Role == MultiplayerRole.Host)
        {
            State.Host.RemoveLost();
            return;
        }

        clock.IsPaused = false;
        clock.Speed = 1;
        State.Client.LeaveIfLost();
    }

    [UnscopedRef]
    public bool TryTakeWorld(out ReadOnlySpan<byte> world)
    {
        world = default;
        if (Role != MultiplayerRole.Client || !State.Client.TryTakeWorld(out world))
        {
            return false;
        }

        State.HeardSounds.Clear();
        return true;
    }

    public void ChangeWorld()
    {
        if (Role == MultiplayerRole.Host)
        {
            State.Host.ChangeWorld();
        }
    }

    public bool IsWorldWanted(World world)
    {
        return Role == MultiplayerRole.Host && State.Host.ClientCount > 0 && State.Host.IsWorldWanted(GetStateHash(world));
    }

    public void SendWorld(World world, ReadOnlySpan<byte> bytes)
    {
        if (Role == MultiplayerRole.Host)
        {
            State.Host.SendWorld(bytes, GetStateHash(world));
        }
    }

    [EndsRef]
    public bool TryStep(World world, ref StepClock clock)
    {
        if (Role != MultiplayerRole.Client)
        {
            return clock.TryStep();
        }

        TakeSounds(world);
        ref var client = ref State.Client;
        if (client.IsRestoreWanted)
        {
            world.Restore(State.Confirmed);
            State.HeardSounds.GoBack(client.StepCount);
        }
        else if (client.IsSaveWanted)
        {
            world.Save(State.Confirmed);
        }

        if (client.TryStep(ref clock))
        {
            return true;
        }

        GiveSounds(world);
        return false;
    }

    public void PlayStep(ReadOnlySpan<byte> input, out MultiplayerStep step)
    {
        step = default;
        if (!IsAlive)
        {
            Checks.Fail("A step was played in a match that wasn't joined, or that was left."u8);
            return;
        }

        if (IsInputWanted && input.Length != State.Rules.InputBytes)
        {
            Checks.Fail("A step was played with an input of {0} bytes in a match whose inputs have {1}."u8, input.Length, State.Rules.InputBytes);
            return;
        }

        if (Role == MultiplayerRole.Host)
        {
            State.Host.PlayStep(input, out step);
        }
        else
        {
            State.Client.PlayStep(input, out step);
        }
    }

    public void SetStateHash(World world)
    {
        if (Role == MultiplayerRole.Host)
        {
            State.Host.SetStateHash(GetStateHash(world));
        }
        else if (Role == MultiplayerRole.Client)
        {
            State.Client.SetStateHash(GetStateHash(world));
        }
    }

    public void Send()
    {
        if (Role == MultiplayerRole.Host)
        {
            State.Host.Send();
            SendPackets(ref State.Host.Outbox);
        }
        else if (Role == MultiplayerRole.Client)
        {
            State.Client.Send();
            SendPackets(ref State.Client.Outbox);
        }
    }

    public void Leave(MultiplayerEndReason reason)
    {
        if (Role == MultiplayerRole.Host)
        {
            State.Host.RemoveAll(reason);
            SendPackets(ref State.Host.Outbox);
        }
        else if (Role == MultiplayerRole.Client)
        {
            State.Client.Leave(reason);
            SendPackets(ref State.Client.Outbox);
        }
    }

    [EndsRef]
    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        Leave(MultiplayerEndReason.Left);
        State.Host.Destroy();
        State.Client.Destroy();
        State.Confirmed.Destroy();
        State.HeardSounds.Destroy();
        State.Socket.Destroy();
        Multiplayer.IsInMatch = false;
        Multiplayer.IsClient = false;
        _allocator.Free(State.Block);
        _allocator.Destroy();
    }

    private static Result<MultiplayerSession> Create(
        in MultiplayerOptions options,
        ushort port,
        out MultiplayerKey key)
    {
        key = default;
        var checkedOptions = MultiplayerRules.Create(options, out var rules);
        if (checkedOptions.IsError)
        {
            return checkedOptions.Error;
        }

        if (Multiplayer.MatchReplay.IsAlive && !MultiplayerRecording.TryReplay(out key, ref rules))
        {
            return new Error(ErrorCode.NotFound, "The recording has no match that starts in this frame."u8);
        }

        if (!Multiplayer.MatchReplay.IsAlive && !MultiplayerKey.TryCreate(out key))
        {
            return new Error(ErrorCode.NativeFunctionFailed, "The operating system gave no random numbers for the match."u8);
        }

        var opened = MultiplayerSocket.Create(port, out var socket);
        if (opened.IsError)
        {
            return opened.Error;
        }

        MultiplayerRecording.Record(key, rules);

        var allocator = Memory.CreateAllocator(Memory.GeneralBudget, new StringInline("Multiplayer"u8));
        var block = allocator.Allocate<MultiplayerSessionState>(1);
        ref var state = ref block.GetRef<MultiplayerSessionState>(0);
        state = default;
        state.Block = block;
        state.Rules = rules;
        state.Socket = socket;
        Multiplayer.IsInMatch = true;
        return new MultiplayerSession(allocator, (MultiplayerSessionState*)block.Address);
    }

    private static ulong GetStateHash(World world)
    {
        Profiler.Begin("State hash"u8);
        var stateHash = world.GetStateHash();
        Profiler.End();
        return stateHash;
    }

    private void TakeSounds(World world)
    {
        if (!world.Has<SoundQueue>())
        {
            return;
        }

        ref var queue = ref world.Get<SoundQueue>();
        ref var client = ref State.Client;
        if (client.StepKind == MultiplayerStepKind.None)
        {
            State.Sounds = queue;
            queue = default;
            return;
        }

        var canBeHeard = client.StepKind != MultiplayerStepKind.Repeated && !client.IsStepLate;
        while (queue.TryTake(out var play))
        {
            State.HeardSounds.Add(play, client.PlayedStep, canBeHeard);
        }
    }

    private void GiveSounds(World world)
    {
        if (!world.Has<SoundQueue>())
        {
            return;
        }

        State.HeardSounds.TakeNew(ref State.Sounds);
        world.Get<SoundQueue>() = State.Sounds;
    }

    private void SendPackets(ref MultiplayerOutbox outbox)
    {
        for (var i = 0; i < outbox.Count; i++)
        {
            ref readonly var packet = ref outbox.Get(i);
            State.Socket.Send(packet.To, packet.Bytes[..packet.Length]);
        }

        outbox.Clear();
    }
}
