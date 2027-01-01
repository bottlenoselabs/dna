// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class MultiplayerTestGame : IDisposable
{
    public const int InputBytes = 2;

    public const int WorldBytes = 30_000;

    private static readonly TimeSpan SlowFrameTime = TimeSpan.FromSeconds(1);

    private readonly bool _isHost;
    private readonly TimeSpan _start;
    private MultiplayerHost _host;
    private MultiplayerClient _client;
    private ulong _confirmedState;
    private TimeSpan _waitingTime;
    private StepClock _clock = new(MultiplayerTestMatch.StepsPerSecond);

    public MultiplayerTestGame(NetworkAddress address, in MultiplayerRules rules)
    {
        _isHost = true;
        var key = new MultiplayerKey
        {
            First = 1,
            Second = 2
        };
        _host = MultiplayerHost.Create(rules, key);
        Address = address;
    }

    public MultiplayerTestGame(
        NetworkAddress address,
        in MultiplayerRules rules,
        NetworkAddress host,
        TimeSpan now)
    {
        _client = MultiplayerClient.Create(rules, host, (ulong)now.Ticks + 1);
        _start = now;
        Address = address;
    }

    public NetworkAddress Address { get; }

    public ref MultiplayerHost Host => ref _host;

    public ref MultiplayerClient Client => ref _client;

    public ulong State { get; set; }

    public ulong ConfirmedState
    {
        get => _isHost ? State : _confirmedState;
        set => _confirmedState = value;
    }

    public byte[] Input { get; set; } = new byte[InputBytes];

    public bool IsSlow { get; set; }

    public int WorldCount { get; private set; }

    public int WorldLength { get; set; } = WorldBytes;

    public long StepCount => _isHost ? _host.StepCount : _client.StepCount;

    public Dictionary<long, ulong> States { get; } = [];

    public List<MultiplayerTestStep> Steps { get; } = [];

    public List<MultiplayerTestStep> NewSteps { get; } = [];

    public int GuessedCount { get; private set; }

    public void Receive(IEnumerable<MultiplayerTestPacket> packets, TimeSpan now)
    {
        _host.Now = now;
        _client.Now = now - _start;
        foreach (var packet in packets)
        {
            if (_isHost)
            {
                _host.Receive(packet.From, packet.Bytes);
            }
            else
            {
                _client.Receive(packet.From, packet.Bytes);
            }
        }

        if (_isHost)
        {
            _host.RemoveLost();
        }
        else
        {
            _client.LeaveIfLost();
        }
    }

    public void Play(TimeSpan elapsedTime)
    {
        _waitingTime += elapsedTime;
        if (IsSlow && _waitingTime < SlowFrameTime)
        {
            return;
        }

        elapsedTime = _waitingTime;
        _waitingTime = TimeSpan.Zero;
        if (_isHost && _host.IsWorldWanted(State))
        {
            SendWorld();
        }
        else if (!_isHost && _client.TryTakeWorld(out var world))
        {
            State = BinaryPrimitives.ReadUInt64LittleEndian(world);
            Assert.True(world[sizeof(ulong)..].SequenceEqual(CreateWorld().AsSpan(sizeof(ulong))));
            WorldCount++;
        }

        _clock.Advance(elapsedTime);
        while (TryStep())
        {
            PlayStep();
        }
    }

    public void Send(MultiplayerTestNetwork network, TimeSpan now)
    {
        if (_isHost)
        {
            _host.Send();
            network.Send(Address, ref _host.Outbox, now);
        }
        else
        {
            _client.Send();
            network.Send(Address, ref _client.Outbox, now);
        }
    }

    public void Dispose()
    {
        _host.Destroy();
        _client.Destroy();
    }

    private bool TryStep()
    {
        if (_isHost)
        {
            return _clock.TryStep();
        }

        if (_client.IsRestoreWanted)
        {
            State = _confirmedState;
        }
        else if (_client.IsSaveWanted)
        {
            _confirmedState = State;
        }

        return _client.TryStep(ref _clock);
    }

    private void PlayStep()
    {
        MultiplayerStep step;
        if (_isHost)
        {
            _host.PlayStep(Input, out step);
        }
        else
        {
            _client.PlayStep(Input, out step);
        }

        for (var player = 0; player < MultiplayerTestMatch.PlayerCount; player++)
        {
            if (step.IsPlaying(player))
            {
                State = BytesHash.Add(State, (ulong)player);
                State = BytesHash.Add(State, step.GetInput(player));
            }
        }

        if (_isHost)
        {
            _host.SetStateHash(State);
        }
        else if (_client.IsStateHashWanted)
        {
            _client.SetStateHash(State);
        }

        KeepStep(step);
    }

    private void KeepStep(in MultiplayerStep step)
    {
        if (_isHost || _client.StepKind == MultiplayerStepKind.Confirmed)
        {
            GuessedCount = 0;
            Steps.Add(new MultiplayerTestStep(step));
            States[StepCount] = State;
            return;
        }

        GuessedCount++;
        if (_client.StepKind == MultiplayerStepKind.New)
        {
            NewSteps.Add(new MultiplayerTestStep(step));
        }
    }

    private void SendWorld()
    {
        var world = CreateWorld();
        BinaryPrimitives.WriteUInt64LittleEndian(world, State);
        _host.SendWorld(world, State);
        WorldCount++;
    }

    private byte[] CreateWorld()
    {
        var world = new byte[WorldLength];
        for (var i = sizeof(ulong); i < world.Length; i++)
        {
            world[i] = (byte)(i - sizeof(ulong));
        }

        return world;
    }
}
