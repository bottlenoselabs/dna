// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerGuessTests : IDisposable
{
    private const byte Jump = 1;
    private const int MostGuessedSteps = MultiplayerTestMatch.StepsPerSecond / 2;

    private readonly MultiplayerTestMatch _match;

    public MultiplayerGuessTests()
    {
        LogMessages.Capture();
        _match = new MultiplayerTestMatch();
        SetTrip(100);
    }

    public void Dispose()
    {
        _match.Dispose();
        LogMessages.Release();
    }

    [Fact]
    public void GivenASlowNetwork_WhenAClientPresses_ThenItsOwnNextStepHasItAndTheHostsDoesNotYet()
    {
        var client = JoinAndPlay();

        client.Input = [Jump, 7];
        _match.RunFrame();

        Assert.Equal([Jump, 7], client.NewSteps[^1].GetInput(1)[..2].ToArray());
        Assert.Equal([0, 0], _match.Host.Steps[^1].GetInput(1)[..2].ToArray());
    }

    [Fact]
    public void GivenASlowNetwork_WhenOnlyAClientChangesItsInput_ThenWhatItGuessedIsWhatTheHostPlaysLater()
    {
        var client = JoinAndPlay();
        var guesses = new Dictionary<long, ulong>();

        for (var i = 0; i < 300; i++)
        {
            client.Input = [(byte)(i / 9 % 4), (byte)(i * 3)];
            _match.RunFrame();
            guesses[client.StepCount + client.GuessedCount] = client.State;
        }

        _match.Run(1);

        Assert.InRange(client.GuessedCount, 10, 16);
        Assert.InRange(guesses.Count, 290, 300);
        Assert.All(guesses, guess => Assert.Equal(_match.Host.States[guess.Key], guess.Value));
    }

    [Fact]
    public void GivenInputsThatWaitAtTheHost_WhenAClientGuesses_ThenItStillPlaysEachOfItsInputsOnce()
    {
        var client = JoinAndPlay();
        var usualCount = client.GuessedCount;
        _match.Network.CutOff = client.Address;
        _match.Run(0.1);
        _match.Network.CutOff = default;
        _match.Run(0.25);
        var guesses = new Dictionary<long, ulong>();

        for (var i = 0; i < 6; i++)
        {
            client.Input = [0, (byte)(i + 1)];
            _match.RunFrame();
            guesses[client.StepCount + client.GuessedCount] = client.State;
        }

        var waitingCount = client.GuessedCount - usualCount;
        _match.Run(0.5);

        Assert.InRange(waitingCount, 3, 10);
        Assert.All(guesses, guess => Assert.Equal(_match.Host.States[guess.Key], guess.Value));
    }

    [Fact]
    public void GivenASlowNetwork_WhenAClientGuesses_ThenTheHostKeepsDoingWhatItDidLast()
    {
        _match.Host.Input = [0, 5];
        var client = JoinAndPlay();

        _match.Host.Input = [Jump, 6];
        _match.RunFrame();
        var before = client.NewSteps[^1];
        _match.Run(0.2);

        Assert.Equal([0, 5], before.GetInput(0)[..2].ToArray());
        Assert.Equal([Jump, 6], client.NewSteps[^1].GetInput(0)[..2].ToArray());
    }

    [Fact]
    public void WhenTheHostIsSilent_ThenAClientGuessesHalfASecondAndWaits()
    {
        var client = JoinAndPlay();
        _match.Network.CutOff = client.Address;
        _match.Run(1);
        var newCount = client.NewSteps.Count;
        var state = client.State;

        _match.Run(1);

        Assert.Equal(MostGuessedSteps, client.GuessedCount);
        Assert.Equal(newCount, client.NewSteps.Count);
        Assert.Equal(state, client.State);
    }

    [Fact]
    public void GivenALongSilence_WhenTheNetworkIsBack_ThenTheClientPlaysTheStepsItMissedInAFewFrames()
    {
        var client = JoinAndPlay();
        _match.Network.CutOff = client.Address;
        _match.Run(2);
        _match.Network.CutOff = default;

        var mostAtOnce = 0;
        for (var i = 0; i < 60; i++)
        {
            var before = client.Steps.Count;
            _match.RunFrame();
            mostAtOnce = Math.Max(mostAtOnce, client.Steps.Count - before);
        }

        Assert.Equal(MultiplayerRules.MostConfirmedStepsAtOnce, mostAtOnce);
        Assert.InRange(_match.Host.StepCount - client.StepCount, 0, 8);
        Assert.InRange(client.GuessedCount, 10, 18);
        Assert.All(client.States, state => Assert.Equal(_match.Host.States[state.Key], state.Value));
    }

    [Fact]
    public void WhenAClientJoins_ThenItDoesNotGuessBeforeItKnowsWhoPlays()
    {
        var client = JoinAndPlay();

        Assert.NotEmpty(client.NewSteps);
        Assert.All(client.NewSteps, static step => Assert.True(step.IsPlaying(0)));
    }

    [Fact]
    public void WhenTheHostChangesItsWorld_ThenAClientDoesNotGuessInItFromTheOldOnesSteps()
    {
        SetTrip(20);
        var client = JoinAndPlay();
        _match.Host.State++;
        while (client.WorldCount < 2)
        {
            client.NewSteps.Clear();
            _match.RunFrame();
        }

        var countWithTheWorld = client.NewSteps.Count;
        _match.Run(1);

        Assert.Equal(0, countWithTheWorld);
        Assert.NotEmpty(client.NewSteps);
    }

    [Fact]
    public void WhenAnOlderPacketArrivesAfterANewerOne_ThenAnInputTheHostUsedIsNotPlayedAgain()
    {
        var client = JoinAndPlay();
        _match.Network.CutOff = client.Address;
        var sentCount = _match.Network.Sent.Count;
        _match.Run(0.1);
        var packets = _match.Network.Sent.Skip(sentCount).Where(packet => packet.To == client.Address).ToArray();
        var before = client.GuessedCount;

        client.Receive([packets[^1], packets[0]], _match.Now);
        client.Play(TimeSpan.Zero);

        var usedCount = packets.Length;
        Assert.InRange(before - client.GuessedCount, usedCount, usedCount + 13);
    }

    [Fact]
    public void GivenAPlaceSomeoneHad_WhenAClientJoinsInIt_ThenEachOfItsPressesIsPlayedOnce()
    {
        var first = _match.Join(2);
        _match.Run(0.5);
        _ = _match.Join(3);
        _match.Run(5);
        first.Client.Leave(MultiplayerEndReason.Left);
        _match.Run(0.3);
        _ = _match.Clients.Remove(first);
        first.Dispose();
        _match.Network.LostShare = 0.3;
        var client = _match.Join(2);
        _match.Run(2);
        _match.Network.LostShare = 0;
        client.NewSteps.Clear();
        _match.Host.Steps.Clear();

        for (var i = 0; i < 300; i++)
        {
            client.Input = [i % 30 == 0 ? Jump : (byte)0, 0];
            _match.RunFrame();
        }

        client.Input = [0, 0];
        _match.Run(1);

        var pressCount = client.NewSteps.Count(static step => step.GetInput(1)[0] == Jump);
        Assert.InRange(pressCount, 8, 10);
        Assert.Equal(pressCount, _match.Host.Steps.Count(static step => step.GetInput(1)[0] == Jump));
    }

    private void SetTrip(int milliseconds)
    {
        _match.Network.ShortestTrip = TimeSpan.FromMilliseconds(milliseconds);
        _match.Network.LongestTrip = TimeSpan.FromMilliseconds(milliseconds);
    }

    private MultiplayerTestGame JoinAndPlay()
    {
        var client = _match.Join(2);
        _match.Run(3);
        return client;
    }
}
