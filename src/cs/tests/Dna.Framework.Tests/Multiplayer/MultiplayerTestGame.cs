// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class MultiplayerTestGame : IDisposable
{
    public const int InputBytes = 2;

    public const int WorldBytes = 30_000;

    private readonly bool _isHost;
    private readonly TimeSpan _start;
    private MultiplayerHost _host;
    private MultiplayerClient _client;
    private GameClock _clock = new(MultiplayerTestMatch.StepsPerSecond);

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

    public byte[] Input { get; set; } = new byte[InputBytes];

    public bool IsSlow { get; set; }

    public int WorldCount { get; private set; }

    public int WorldLength { get; set; } = WorldBytes;

    public long StepCount => _isHost ? _host.StepCount : _client.StepCount;

    public Dictionary<long, ulong> States { get; } = [];

    public List<MultiplayerStep> Steps { get; } = [];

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
        if (_isHost && _host.IsWorldWanted(State))
        {
            SendWorld();
        }
        else if (!_isHost && _client.TryTakeWorld(out var world))
        {
            State = BitConverter.ToUInt64(world.AsSpan());
            Assert.True(world.AsSpan()[sizeof(ulong)..].SequenceEqual(CreateWorld().AsSpan(sizeof(ulong))));
            WorldCount++;
        }

        _clock.Advance(IsSlow ? elapsedTime / 4 : elapsedTime);
        for (var extra = _isHost || IsSlow ? 0 : _client.TakeExtraStepCount(); extra > 0; extra--)
        {
            _clock.StepOnce();
        }

        while ((_isHost || _client.CanStep) && _clock.TryStep())
        {
            PlayStep();
        }

        _clock.DropLateSteps();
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

        Steps.Add(step);
        for (var player = 0; player < MultiplayerTestMatch.PlayerCount; player++)
        {
            if (step.IsPlaying(player))
            {
                State = AppStateHash.Add(State, (ulong)player);
                State = AppStateHash.Add(State, step.GetInput(player));
            }
        }

        States[StepCount] = State;
        if (_isHost)
        {
            _host.SetStateHash(State);
        }
        else if (_client.IsStateHashWanted)
        {
            _client.SetStateHash(State);
        }
    }

    private void SendWorld()
    {
        var world = CreateWorld();
        _ = BitConverter.TryWriteBytes(world, State);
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
