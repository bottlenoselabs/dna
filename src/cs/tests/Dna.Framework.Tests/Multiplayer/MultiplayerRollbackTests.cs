// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerRollbackTests : IDisposable
{
    private const double MostSecondsToArrive = 10;
    private const int MostGuessedSteps = 30;

    private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1.0 / 60);

    private readonly Sound _soundOfStep = new(new Id<SoundState>(1, default));
    private readonly Sound _soundOfMenu = new(new Id<SoundState>(2, default));
    private readonly World _hostWorld;
    private readonly World _clientWorld;
    private GameClock _hostClock = new(60);
    private GameClock _clientClock = new(60);
    private readonly MultiplayerSession _host;
    private readonly MultiplayerSession _client;
    private int _newCount;

    public MultiplayerRollbackTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(1).IsError);
        _hostWorld = World.Create("Host"u8);
        _clientWorld = World.Create("Client"u8);
        _hostWorld.Set(default(TestSpeed));
        _clientWorld.Set(default(SoundQueue));
        var options = new MultiplayerOptions
        {
            Version = "1.0"u8,
            PlayerCount = 2,
            InputBytes = 1,
            StepsPerSecond = 60
        };
        _host = MultiplayerSession.CreateHost(options, 0).Value;
        Assert.True(NetworkAddress.TryParse(Encoding.UTF8.GetBytes($"127.0.0.1:{_host.Port}"), 0, out var address));
        _client = MultiplayerSession.CreateClient(options, address).Value;
    }

    public void Dispose()
    {
        _host.Destroy();
        _client.Destroy();
        _clientWorld.Destroy();
        _hostWorld.Destroy();
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("A step was played", StringComparison.Ordinal));
        Jobs.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenTheHostIsSilent_ThenTheClientsWorldHasEachOfItsStepsAndGuessesOnce()
    {
        PlayUntilGuessing();
        var expected = _hostWorld.Get<TestSpeed>().Value + MostGuessedSteps;

        for (var i = 0; i < 2 * MostGuessedSteps; i++)
        {
            _ = PlayClient(FrameTime);
        }

        var last = Stopwatch.GetTimestamp();
        while (_clientWorld.Get<TestSpeed>().Value != expected && _client.Status == MultiplayerStatus.Playing)
        {
            var now = Stopwatch.GetTimestamp();
            _ = PlayClient(Stopwatch.GetElapsedTime(last, now));
            last = now;
        }

        Assert.Equal(expected, _clientWorld.Get<TestSpeed>().Value);
    }

    [Fact]
    public void WhenStepsArePlayedAgain_ThenOnlyTheSoundsFromBeforeThemAreKept()
    {
        PlayUntilGuessing();
        _ = TakeSounds();
        _clientWorld.Get<SoundQueue>().Play(_soundOfMenu);
        var newCount = _newCount;

        var stepCount = 0;
        var start = Stopwatch.GetTimestamp();
        while (stepCount == 0 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            PlayHost();
            stepCount = PlayClient(TimeSpan.Zero);
        }

        Assert.True(stepCount > 0);
        Assert.Equal(newCount, _newCount);
        Assert.Equal([_soundOfMenu.Id], TakeSounds());
    }

    [Fact]
    public void WhenANewStepIsPlayed_ThenItsSoundIsKept()
    {
        PlayUntilGuessing();
        _ = TakeSounds();
        var newCount = _newCount;

        _ = PlayClient(FrameTime * 1.5);

        Assert.InRange(_newCount - newCount, 1, 2);
        Assert.Equal([_soundOfStep.Id], TakeSounds());
    }

    private void PlayUntilGuessing()
    {
        var start = Stopwatch.GetTimestamp();
        while (_newCount < 5 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            PlayHost();
            _ = PlayClient(FrameTime);
        }

        Assert.True(_newCount >= 5);
    }

    private void PlayHost()
    {
        _host.Receive(FrameTime, ref _hostClock);
        if (_host.IsWorldWanted(_hostWorld))
        {
            var bytes = ArrayBounded.Create<byte>(Memory.Allocator, _hostWorld.CountBytes());
            _hostWorld.Write(bytes);
            _host.SendWorld(_hostWorld, bytes.AsSpan());
            bytes.Destroy();
        }

        _hostClock.StepOnce();
        while (_host.TryStep(_hostWorld, ref _hostClock))
        {
            Assert.True(_host.IsInputWanted);
            _host.PlayStep([1], out _);
            _hostWorld.Get<TestSpeed>().Value++;
            _host.SetStateHash(_hostWorld);
        }

        _host.Send();
    }

    private int PlayClient(TimeSpan elapsedTime)
    {
        _client.Receive(elapsedTime, ref _clientClock);
        if (_client.TryTakeWorld(out var received))
        {
            Assert.False(_clientWorld.Read(received).IsError);
        }

        var stepCount = 0;
        _clientClock.Advance(elapsedTime);
        while (_client.TryStep(_clientWorld, ref _clientClock))
        {
            stepCount++;
            _newCount += _client.IsInputWanted ? 1 : 0;
            _client.PlayStep(_client.IsInputWanted ? [2] : default, out _);
            _clientWorld.Get<TestSpeed>().Value++;
            _clientWorld.Get<SoundQueue>().Play(_soundOfStep);
            if (_client.IsStateHashWanted)
            {
                _client.SetStateHash(_clientWorld);
            }
        }

        _client.Send();
        return stepCount;
    }

    private List<Id<SoundState>> TakeSounds()
    {
        var sounds = new List<Id<SoundState>>();
        while (_clientWorld.Get<SoundQueue>().TryTake(out var play))
        {
            sounds.Add(play.Sound.Id);
        }

        return sounds;
    }
}
