// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerSessionTests : IDisposable
{
    private const double MostSecondsToArrive = 10;

    private readonly World _hostWorld;
    private readonly World _clientWorld;
    private readonly HashSet<byte> _hostInputs = [];
    private StepClock _hostClock = new(60);
    private StepClock _clientClock = new(60);
    private MultiplayerSession _host;
    private MultiplayerSession _client;

    public MultiplayerSessionTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(1).IsError);
        _hostWorld = World.Create("Host"u8);
        _clientWorld = World.Create("Client"u8);
    }

    public void Dispose()
    {
        _ = Multiplayer.ChooseMatch(default);
        _host.Destroy();
        _client.Destroy();
        _clientWorld.Destroy();
        _hostWorld.Destroy();
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAClientJoinsOverUdp_ThenItPlaysTheHostsStepsInItsWorld()
    {
        var options = CreateOptions();
        _host = MultiplayerSession.CreateHost(options, 0).Value;
        _client = MultiplayerSession.CreateClient(options, GetAddress(_host.Port)).Value;
        _hostWorld.Set(new TestSpeed { Value = 5 });

        var start = Stopwatch.GetTimestamp();
        while (_hostInputs.Count < 10 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = Play(_host, ref _hostClock, _hostWorld);
            _ = Play(_client, ref _clientClock, _clientWorld);
        }

        Assert.InRange(_hostInputs.Count, 10, int.MaxValue);
        Assert.Equal(MultiplayerRole.Client, _client.Role);
        Assert.Equal(1, _client.Player);
        Assert.Equal(5, _clientWorld.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenANetworkDelay_WhenAClientJoins_ThenItsWorldComesLater()
    {
        var delay = TimeSpan.FromMilliseconds(200);
        var options = CreateOptions();
        _host = MultiplayerSession.CreateHost(options, 0).Value;
        Assert.False(Multiplayer.ChooseMatch(new AppCommandLine { NetworkDelay = delay }).IsError);
        _client = MultiplayerSession.CreateClient(options, GetAddress(_host.Port)).Value;

        var clientStepCount = 0;
        var frameCount = 0;
        var start = Stopwatch.GetTimestamp();
        while (clientStepCount == 0 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = Play(_host, ref _hostClock, _hostWorld);
            clientStepCount += Play(_client, ref _clientClock, _clientWorld);
            frameCount++;
        }

        const int repliesBeforeAStep = 3;
        Assert.InRange(clientStepCount, 1, int.MaxValue);
        Assert.InRange(frameCount, (int)(repliesBeforeAStep * delay.TotalSeconds * 60), int.MaxValue);
    }

    [Fact]
    public void GivenAClientThatWaits_WhenItTriesToStep_ThenOnlyOneLateStepIsKept()
    {
        _client = MultiplayerSession.CreateClient(CreateOptions(), GetAddress(MultiplayerSession.DefaultPort)).Value;
        _clientClock.Advance(TimeSpan.FromMilliseconds(200));

        var isStepTaken = _client.TryStep(_clientWorld, ref _clientClock);

        Assert.False(isStepTaken);
        Assert.True(_clientClock.TryStep());
        Assert.False(_clientClock.TryStep());
    }

    [Fact]
    public void GivenAPausedAndSlowedClock_WhenAClientReceives_ThenTheClockRunsAtItsNormalSpeed()
    {
        _client = MultiplayerSession.CreateClient(CreateOptions(), GetAddress(MultiplayerSession.DefaultPort)).Value;
        _clientClock.IsPaused = true;
        _clientClock.Speed = 0.5;

        _client.Receive(TimeSpan.Zero, ref _clientClock);

        Assert.False(_clientClock.IsPaused);
        Assert.Equal(1, _clientClock.Speed);
    }

    [Fact]
    public void GivenAPausedAndSlowedClock_WhenAHostReceives_ThenTheClockStaysAsItIs()
    {
        _host = MultiplayerSession.CreateHost(CreateOptions(), 0).Value;
        _hostClock.IsPaused = true;
        _hostClock.Speed = 0.5;

        _host.Receive(TimeSpan.Zero, ref _hostClock);

        Assert.True(_hostClock.IsPaused);
        Assert.Equal(0.5, _hostClock.Speed);
    }

    [Fact]
    public void GivenNoSession_WhenItIsUsed_ThenTheClockStepsAndNothingIsSent()
    {
        var session = default(MultiplayerSession);
        _hostClock.StepOnce();

        session.Receive(TimeSpan.FromSeconds(1), ref _hostClock);
        var isStepTaken = session.TryStep(_hostWorld, ref _hostClock);
        session.Send();
        session.Destroy();

        Assert.False(session.IsAlive);
        Assert.True(isStepTaken);
        Assert.False(session.IsStateHashWanted);
        Assert.False(session.IsWorldWanted(_hostWorld));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenACopyOfASession_WhenTheSessionIsDestroyed_ThenTheCopyIsNotAliveAndCanBeDestroyed()
    {
        _host = MultiplayerSession.CreateHost(CreateOptions(), 0).Value;
        var copy = _host;

        _host.Destroy();
        copy.Destroy();

        Assert.False(copy.IsAlive);
        Assert.Equal(MultiplayerRole.None, copy.Role);
        Assert.Equal(MultiplayerStatus.None, copy.Status);
        Assert.Equal(0, copy.Port);
        Assert.True(copy.Host.IsNone);
        Assert.False(App.IsMultiplayer);
    }

    [Fact]
    public void WhenAHostIsCreatedAndDestroyed_ThenThisGameIsNeverAClient()
    {
        _host = MultiplayerSession.CreateHost(CreateOptions(), 0).Value;
        Assert.False(Multiplayer.IsClient);

        _host.Destroy();

        Assert.False(Multiplayer.IsClient);
    }

    [Fact]
    public void WhenAClientIsCreated_ThenThisGameIsAClientUntilItsSessionIsDestroyed()
    {
        _client = MultiplayerSession.CreateClient(CreateOptions(), GetAddress(MultiplayerSession.DefaultPort)).Value;
        Assert.True(Multiplayer.IsClient);
        Assert.True(App.SharedState.IsClient);

        _client.Leave(MultiplayerEndReason.Left);
        Assert.True(Multiplayer.IsClient);
        _client.Destroy();

        Assert.False(Multiplayer.IsClient);
    }

    [Fact]
    public void GivenAClient_WhenItsMatchEnds_ThenItStillSaysWhichHostItJoined()
    {
        var host = GetAddress(4000);
        _client = MultiplayerSession.CreateClient(CreateOptions(), host).Value;
        Assert.Equal(host, _client.Host);

        _client.Leave(MultiplayerEndReason.NoAnswer);

        Assert.Equal(MultiplayerStatus.Ended, _client.Status);
        Assert.Equal(host, _client.Host);
    }

    [Fact]
    public void WhenAClientCannotBeCreated_ThenThisGameIsNotAClient()
    {
        var created = MultiplayerSession.CreateClient(default, GetAddress(MultiplayerSession.DefaultPort));

        Assert.True(created.IsError);
        Assert.False(Multiplayer.IsClient);
    }

    [Fact]
    public void GivenAPortThatIsUsed_WhenAnotherHostIsCreated_ThenItIsAnError()
    {
        _host = MultiplayerSession.CreateHost(CreateOptions(), 0).Value;

        var created = MultiplayerSession.CreateHost(CreateOptions(), _host.Port);

        Assert.True(created.IsError);
    }

    private static MultiplayerOptions CreateOptions()
    {
        return new MultiplayerOptions
        {
            Version = "1.0"u8,
            PlayerCount = 2,
            InputBytes = 1,
            StepsPerSecond = 60
        };
    }

    private static NetworkAddress GetAddress(ushort port)
    {
        Assert.True(NetworkAddress.TryParse(Encoding.UTF8.GetBytes($"127.0.0.1:{port}"), 0, out var address));
        return address;
    }

    private int Play(
        MultiplayerSession session,
        ref StepClock clock,
        World world)
    {
        var elapsedTime = TimeSpan.FromSeconds(1.0 / 60);
        session.Receive(elapsedTime, ref clock);
        if (session.TryTakeWorld(out var received))
        {
            Assert.False(world.Read(received).IsError);
        }

        if (session.IsWorldWanted(world))
        {
            var bytes = ArrayBounded.Create<byte>(Memory.Allocator, world.CountBytes());
            world.Write(bytes);
            session.SendWorld(world, bytes.AsSpan());
            bytes.Destroy();
        }

        var stepCount = 0;
        clock.Advance(elapsedTime);
        while (session.TryStep(world, ref clock))
        {
            session.PlayStep([(byte)clock.StepCount], out var step);
            stepCount++;
            if (session.Role == MultiplayerRole.Client)
            {
                _ = _hostInputs.Add(step.GetInput(0)[0]);
            }

            if (session.IsStateHashWanted)
            {
                session.SetStateHash(world);
            }
        }

        session.Send();
        return stepCount;
    }
}
