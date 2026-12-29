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
    private readonly World _guestWorld;
    private readonly ArrayDynamic<byte> _bytes;
    private GameClock _hostClock = new(60);
    private GameClock _guestClock = new(60);
    private MultiplayerSession _host;
    private MultiplayerSession _guest;

    public MultiplayerSessionTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(1).IsError);
        _hostWorld = World.Create("Host"u8);
        _guestWorld = World.Create("Guest"u8);
        _bytes = ArrayDynamic.Create<byte>(Memory.Allocator);
    }

    public void Dispose()
    {
        _host.Destroy();
        _guest.Destroy();
        _bytes.Destroy();
        _guestWorld.Destroy();
        _hostWorld.Destroy();
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAGuestJoinsOverUdp_ThenItPlaysTheHostsStepsInItsWorld()
    {
        var options = CreateOptions();
        _host = MultiplayerSession.CreateHost(options, 0).Value;
        _guest = MultiplayerSession.CreateGuest(options, GetAddress(_host.Port)).Value;
        _hostWorld.Set(new TestSpeed { Value = 5 });

        var guestStepCount = 0;
        var start = Stopwatch.GetTimestamp();
        while (guestStepCount < 10 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = Play(_host, ref _hostClock, _hostWorld);
            guestStepCount += Play(_guest, ref _guestClock, _guestWorld);
        }

        Assert.InRange(guestStepCount, 10, int.MaxValue);
        Assert.Equal(MultiplayerRole.Guest, _guest.Role);
        Assert.Equal(1, _guest.Player);
        Assert.Equal(5, _guestWorld.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenAGuestThatWaits_WhenItTriesToStep_ThenOnlyOneLateStepIsKept()
    {
        _guest = MultiplayerSession.CreateGuest(CreateOptions(), GetAddress(MultiplayerSession.DefaultPort)).Value;
        _guestClock.Advance(TimeSpan.FromMilliseconds(200));

        var isStepTaken = _guest.TryStep(ref _guestClock);

        Assert.False(isStepTaken);
        Assert.True(_guestClock.TryStep());
        Assert.False(_guestClock.TryStep());
    }

    [Fact]
    public void GivenNoSession_WhenItIsUsed_ThenTheClockStepsAndNothingIsSent()
    {
        var session = default(MultiplayerSession);
        _hostClock.StepOnce();

        session.Receive(TimeSpan.FromSeconds(1), ref _hostClock);
        var isStepTaken = session.TryStep(ref _hostClock);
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
        Assert.False(App.IsMultiplayer);
    }

    [Fact]
    public void WhenAHostIsCreatedAndDestroyed_ThenThisGameIsNeverAGuest()
    {
        _host = MultiplayerSession.CreateHost(CreateOptions(), 0).Value;
        Assert.False(Multiplayer.IsGuest);

        _host.Destroy();

        Assert.False(Multiplayer.IsGuest);
    }

    [Fact]
    public void WhenAGuestIsCreated_ThenThisGameIsAGuestUntilItsSessionIsDestroyed()
    {
        _guest = MultiplayerSession.CreateGuest(CreateOptions(), GetAddress(MultiplayerSession.DefaultPort)).Value;
        Assert.True(Multiplayer.IsGuest);
        Assert.True(App.SharedState.IsGuest);

        _guest.Leave(MultiplayerEndReason.Left);
        Assert.True(Multiplayer.IsGuest);
        _guest.Destroy();

        Assert.False(Multiplayer.IsGuest);
    }

    [Fact]
    public void WhenAGuestCannotBeCreated_ThenThisGameIsNotAGuest()
    {
        var created = MultiplayerSession.CreateGuest(default, GetAddress(MultiplayerSession.DefaultPort));

        Assert.True(created.IsError);
        Assert.False(Multiplayer.IsGuest);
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
        ref GameClock clock,
        World world)
    {
        var elapsedTime = TimeSpan.FromSeconds(1.0 / 60);
        session.Receive(elapsedTime, ref clock);
        if (session.TryTakeWorld(out var bytes))
        {
            Assert.False(world.Read(bytes).IsError);
        }

        if (session.IsWorldWanted(world))
        {
            _bytes.Clear();
            world.Write(_bytes);
            session.SendWorld(world, _bytes.AsSpan());
        }

        var stepCount = 0;
        clock.Advance(elapsedTime);
        while (session.TryStep(ref clock))
        {
            session.PlayStep([1], out _);
            stepCount++;
            if (session.IsStateHashWanted)
            {
                session.SetStateHash(world);
            }
        }

        session.Send();
        return stepCount;
    }
}
