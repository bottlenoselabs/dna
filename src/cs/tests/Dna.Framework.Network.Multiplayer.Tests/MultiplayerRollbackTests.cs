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
    private static readonly TimeSpan PollTime = TimeSpan.FromMilliseconds(1);

    private readonly Sound _soundOfStep = new(new Handle<SoundState>(1, default));
    private readonly Sound _soundOfHost = new(new Handle<SoundState>(3, default));
    private readonly Sound _soundOfMenu = new(new Handle<SoundState>(2, default));
    private readonly World _hostWorld;
    private readonly World _clientWorld;
    private StepClock _hostClock = new(60);
    private StepClock _clientClock = new(60);
    private readonly MultiplayerSession _host;
    private readonly MultiplayerSession _client;
    private int _newCount;
    private int _oldCount;
    private bool _isNoisy;
    private int _jumpStep;
    private int _noisyStep;
    private bool _isGuessWrong;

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
        PlayUntilTheClientWaits();

        Assert.Equal(_hostWorld.Get<TestSpeed>().Value + MostGuessedSteps, _clientWorld.Get<TestSpeed>().Value);
    }

    [Fact]
    public void GivenASoundOfTheMenu_WhenStepsArePlayedAgain_ThenItIsKept()
    {
        PlayUntilTheClientIsAhead();
        _ = TakeSounds();
        _clientWorld.Get<SoundQueue>().Play(_soundOfMenu);
        var newCount = _newCount;

        _ = PlayHostsNextStep();

        Assert.Equal(newCount, _newCount);
        Assert.Contains(_soundOfMenu.Handle, TakeSounds());
    }

    [Fact]
    public void GivenAGuessedStepWithASound_WhenItIsPlayedAgainManyTimes_ThenItsSoundIsHeardOnce()
    {
        PlayUntilGuessing();
        _noisyStep = _clientWorld.Get<TestSpeed>().Value + 3;
        var heard = new List<Handle<SoundState>>();
        for (var i = 0; i < MostGuessedSteps / 4; i++)
        {
            _ = PlayClient(FrameTime);
            heard.AddRange(TakeSounds());
        }

        for (var i = 0; i < MostGuessedSteps; i++)
        {
            _ = PlayHostsNextStep();
            heard.AddRange(TakeSounds());
        }

        Assert.Single(heard, sound => sound == _soundOfHost.Handle);
    }

    [Fact]
    public void WhenANewStepIsPlayed_ThenItsSoundIsKept()
    {
        PlayUntilGuessing();
        _ = TakeSounds();
        var newCount = _newCount;

        _ = PlayClient(FrameTime * 1.5);

        Assert.InRange(_newCount - newCount, 1, 2);
        Assert.Equal([_soundOfStep.Handle], TakeSounds());
    }

    [Fact]
    public void WhenTheHostJumpsUnexpectedly_ThenItsSoundIsHeardOnce()
    {
        PlayUntilGuessing();
        _ = TakeSounds();
        _jumpStep = _hostWorld.Get<TestSpeed>().Value + 1;
        PlayHost();

        var heard = new List<Handle<SoundState>>();
        var start = Stopwatch.GetTimestamp();
        while (!heard.Contains(_soundOfHost.Handle) && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = PlayClient(TimeSpan.Zero);
            heard.AddRange(TakeSounds());
        }

        for (var i = 0; i < 20; i++)
        {
            PlayHost();
            _ = PlayClient(FrameTime);
            heard.AddRange(TakeSounds());
        }

        Assert.Single(heard, sound => sound == _soundOfHost.Handle);
    }

    [Fact]
    public void GivenALongSilence_WhenTheHostsStepsArrive_ThenSoundsFromLongAgoAreNotHeard()
    {
        PlayUntilGuessing();
        _ = TakeSounds();
        _jumpStep = _hostWorld.Get<TestSpeed>().Value + 1;
        PlayHost(2 * MostGuessedSteps);

        var expected = _hostWorld.Get<TestSpeed>().Value;
        var heard = new List<Handle<SoundState>>();
        var start = Stopwatch.GetTimestamp();
        while (_clientWorld.Get<TestSpeed>().Value < expected && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = PlayClient(TimeSpan.Zero);
            heard.AddRange(TakeSounds());
        }

        Assert.True(_clientWorld.Get<TestSpeed>().Value >= expected);
        Assert.DoesNotContain(_soundOfHost.Handle, heard);
    }

    [Fact]
    public void WhenOnlyAGuessThatIsPlayedAgainHasASound_ThenItIsNotHeard()
    {
        PlayUntilTheClientIsAhead();
        _ = TakeSounds();
        _isGuessWrong = true;
        var stepCount = PlayHostsNextStep();

        Assert.True(stepCount > 1);
        Assert.DoesNotContain(_soundOfHost.Handle, TakeSounds());
    }

    [Fact]
    public void GivenASoundOfTheMenu_WhenAStepSoonHasTheSameSound_ThenThatIsHeardToo()
    {
        PlayUntilGuessing();
        _ = PlayClient(FrameTime);
        _ = PlayClient(FrameTime);
        _clientWorld.Get<SoundQueue>().Play(_soundOfHost);
        _ = PlayClient(FrameTime * 1.5);
        Assert.Contains(_soundOfHost.Handle, TakeSounds());
        _jumpStep = _hostWorld.Get<TestSpeed>().Value + 1;
        PlayHost();

        var heard = new List<Handle<SoundState>>();
        var start = Stopwatch.GetTimestamp();
        while (heard.Count == 0 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = PlayClient(TimeSpan.Zero);
            heard.AddRange(TakeSounds().FindAll(sound => sound == _soundOfHost.Handle));
        }

        Assert.NotEmpty(heard);
    }

    [Fact]
    public void GivenGuessesInAnOldWorld_WhenAStepOfANewWorldHasTheirSound_ThenItIsHeard()
    {
        PlayUntilGuessing();
        _isNoisy = true;
        PlayUntilTheClientIsAhead();
        _isNoisy = false;
        _hostWorld.Get<TestSpeed>().Value = 1000;
        PlayUntil(() => _clientWorld.Get<TestSpeed>().Value == 1000);
        _ = TakeSounds();

        _jumpStep = 1001;
        _ = PlayHostsNextStep();

        Assert.Contains(_soundOfHost.Handle, TakeSounds());
    }

    private void PlayUntilGuessing()
    {
        PlayUntil(() => _client.Status == MultiplayerStatus.Playing);
        for (var i = 0; i < 5; i++)
        {
            _ = PlayHostsNextStep();
            _ = PlayClient(FrameTime);
        }

        Assert.True(_newCount > 0);
    }

    private void PlayUntil(Func<bool> isDone)
    {
        var start = Stopwatch.GetTimestamp();
        while (!isDone() && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            PlayHost(0);
            _ = PlayClient(TimeSpan.Zero);
        }

        Assert.True(isDone());
    }

    private void PlayUntilTheClientWaits()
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
    }

    private void PlayUntilTheClientIsAhead()
    {
        PlayUntilGuessing();
        for (var i = 0; i < MostGuessedSteps / 4; i++)
        {
            _ = PlayClient(FrameTime);
        }
    }

    private int PlayHostsNextStep()
    {
        var before = _oldCount;
        PlayHost();
        PlayUntil(() => _oldCount > before);
        return _oldCount - before;
    }

    private void PlayHost(int stepCount = 1)
    {
        _host.Receive(stepCount == 0 ? PollTime : FrameTime, ref _hostClock);
        if (_host.IsWorldWanted(_hostWorld))
        {
            var bytes = ArrayBounded.Create<byte>(Memory.Allocator, _hostWorld.CountBytes());
            _hostWorld.Write(bytes);
            _host.SendWorld(_hostWorld, bytes.AsSpan());
            bytes.Destroy();
        }

        for (var i = 0; i < stepCount; i++)
        {
            _hostClock.StepOnce();
        }

        while (_host.TryStep(_hostWorld, ref _hostClock))
        {
            Assert.True(_host.IsInputWanted);
            _host.PlayStep([_hostWorld.Get<TestSpeed>().Value + 1 == _jumpStep ? (byte)4 : (byte)1], out _);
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
            _oldCount += _client.IsInputWanted ? 0 : 1;
            _client.PlayStep(_client.IsInputWanted ? [2] : default, out var step);
            _clientWorld.Get<TestSpeed>().Value++;
            _clientWorld.Get<SoundQueue>().Play(_soundOfStep);
            var isJump = step.GetInput(0)[0] == 4 && _clientWorld.Get<TestSpeed>().Value == _jumpStep;
            if (_isNoisy || isJump || _clientWorld.Get<TestSpeed>().Value == _noisyStep)
            {
                _clientWorld.Get<SoundQueue>().Play(_soundOfHost);
            }

            if (_isGuessWrong && !_client.IsInputWanted && _clientWorld.Get<TestSpeed>().Value > _hostWorld.Get<TestSpeed>().Value)
            {
                _clientWorld.Get<SoundQueue>().Play(_soundOfHost);
            }

            if (_client.IsStateHashWanted)
            {
                _client.SetStateHash(_clientWorld);
            }
        }

        _client.Send();
        return stepCount;
    }

    private List<Handle<SoundState>> TakeSounds()
    {
        var sounds = new List<Handle<SoundState>>();
        while (_clientWorld.Get<SoundQueue>().TryTake(out var play))
        {
            sounds.Add(play.Sound.Handle);
        }

        return sounds;
    }
}
