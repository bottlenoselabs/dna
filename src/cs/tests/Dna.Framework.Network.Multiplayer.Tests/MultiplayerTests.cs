// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class MultiplayerTests : IDisposable
{
    private const byte Jump = 1;

    private readonly MultiplayerTestMatch _match;

    public MultiplayerTests()
    {
        LogMessages.Capture();
        _match = new MultiplayerTestMatch();
    }

    public void Dispose()
    {
        _match.Dispose();
        FailedChecks.Release();
        LogMessages.Release();
    }

    [Fact]
    public void WhenClientsJoin_ThenEachIsAPlayerAndPlaysTheHostsSteps()
    {
        _match.Run(1);

        var first = _match.Join(2);
        _match.Run(1);
        var second = _match.Join(3);
        _match.Run(1);

        Assert.Equal(MultiplayerStatus.Playing, first.Client.Status);
        Assert.Equal(1, first.Client.Player);
        Assert.Equal(2, second.Client.Player);
        Assert.Equal(2, _match.Host.Host.ClientCount);
        var last = _match.Host.Steps[^1];
        bool[] arePlaying = [last.IsPlaying(0), last.IsPlaying(1), last.IsPlaying(2), last.IsPlaying(3)];
        Assert.Equal<bool>([true, true, true, false], arePlaying);
        AssertSameStates(first);
        AssertSameStates(second);
        Assert.InRange(_match.Host.StepCount - first.StepCount, 0, 3);
        Assert.Equal(1, first.WorldCount);
    }

    [Theory]
    [InlineData(0.0, 0, 0)]
    [InlineData(0.05, 20, 60)]
    [InlineData(0.3, 30, 200)]
    public void GivenPacketsThatAreLostLateAndOutOfOrder_WhenPlayersPlay_ThenTheirStatesAreTheSame(
        double lostShare,
        int shortestTrip,
        int longestTrip)
    {
        SetNetwork(lostShare, shortestTrip, longestTrip);
        var first = _match.Join(2);
        var second = _match.Join(3);

        for (var i = 0; i < 1200; i++)
        {
            _match.Host.Input = [(byte)(i / 20 % 4), (byte)i];
            first.Input = [(byte)(i / 9 % 4), (byte)(i * 3)];
            second.Input = [(byte)(i / 31 % 4), (byte)(i * 7)];
            _match.RunFrame();
        }

        Assert.Equal(MultiplayerStatus.Playing, first.Client.Status);
        Assert.Equal(MultiplayerStatus.Playing, second.Client.Status);
        Assert.True(first.States.Count > 1000);
        AssertSameStates(first);
        AssertSameStates(second);
    }

    [Fact]
    public void GivenPacketsThatAreLostAndLate_WhenAClientPressesForOneStep_ThenEachPressIsPlayedOnce()
    {
        SetNetwork(0.2, 20, 120);
        var client = _match.Join(2);
        _match.Run(2);
        _match.Host.Steps.Clear();

        for (var i = 0; i < 1200; i++)
        {
            client.Input = [i % 60 == 0 ? Jump : (byte)0, 0];
            _match.RunFrame();
        }

        client.Input = [0, 0];
        _match.Run(1);

        Assert.Equal(CountPresses(client.Steps), CountPresses(_match.Host.Steps));
        Assert.InRange(CountPresses(_match.Host.Steps), 17, 20);
    }

    [Fact]
    public void GivenALongPause_WhenTheNetworkIsBack_ThenTheClientIsNoLongerLate()
    {
        SetNetwork(0, 20, 30);
        var client = _match.Join(2);
        _match.Run(2);
        _match.Network.CutOff = client.Address;
        _match.Run(2);
        var stepsBehind = _match.Host.StepCount - client.StepCount;

        _match.Network.CutOff = default;
        _match.Run(3);
        client.Input = [0, 77];
        _match.Run(0.2);

        Assert.True(stepsBehind > 100);
        Assert.InRange(_match.Host.StepCount - client.StepCount, 0, 5);
        Assert.Equal(77, _match.Host.Steps[^1].GetInput(1)[1]);
        AssertSameStates(client);
    }

    [Fact]
    public void GivenAHeldButton_WhenAClientIsSilentForAMoment_ThenTheHostLetsGoOfItsButtonsOnly()
    {
        var client = _match.Join(2);
        client.Input = [Jump, 55];
        _match.Run(1);

        _match.Network.CutOff = client.Address;
        _match.Run(0.2);
        var before = _match.Host.Steps[^1];
        _match.Run(0.2);

        Assert.Equal<byte>([Jump, 55], before.GetInput(1)[..2].ToArray());
        Assert.Equal<byte>([0, 55], _match.Host.Steps[^1].GetInput(1)[..2].ToArray());
    }

    [Fact]
    public void WhenAClientIsSilentForLong_ThenBothEndAndTheHostPlaysOn()
    {
        var client = _match.Join(2);
        _match.Run(1);

        _match.Network.CutOff = client.Address;
        _match.Run(5.5);

        Assert.Equal(MultiplayerEndReason.LostConnection, client.Client.EndReason);
        Assert.Equal(0, _match.Host.Host.ClientCount);
        Assert.False(_match.Host.Steps[^1].IsPlaying(1));
    }

    [Fact]
    public void GivenAHostThatWasFrozen_WhenItGetsAClientsPacket_ThenTheClientStays()
    {
        var client = _match.Join(2);
        _match.Run(1);
        var packet = _match.Network.GetLastSent(sent => sent.From == client.Address);

        _match.Host.Receive([packet], TimeSpan.FromSeconds(7));

        Assert.Equal(1, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void WhenAClientLeaves_ThenItIsNoLongerPlayingAndCanComeBack()
    {
        var client = _match.Join(2);
        _match.Run(1);

        client.Client.Leave(MultiplayerEndReason.Left);
        _match.Run(0.1);
        var afterLeaving = _match.Host.Steps[^1];
        var again = _match.Join(2);
        _ = _match.Clients.Remove(client);
        _match.Run(1);

        client.Dispose();
        Assert.False(afterLeaving.IsPlaying(1));
        Assert.Equal(1, again.Client.Player);
        Assert.True(_match.Host.Steps[^1].IsPlaying(1));
        AssertSameStates(again);
    }

    [Fact]
    public void WhenSomeoneElseJoinsAfterAClientLeft_ThenTheyGetAPlaceNobodyHadBefore()
    {
        var client = _match.Join(2);
        _match.Run(1);
        client.Client.Leave(MultiplayerEndReason.Left);
        _match.Run(0.1);

        var other = _match.Join(3);
        _match.Run(1);

        Assert.Equal(2, other.Client.Player);
    }

    [Fact]
    public void WhenAClientHasAnotherVersion_ThenItIsRefused()
    {
        var client = _match.Join(2, "2.0"u8);

        _match.Run(1);

        Assert.Equal(MultiplayerEndReason.OtherVersion, client.Client.EndReason);
        Assert.Equal(0, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void GivenAFullMatch_WhenAnotherClientJoins_ThenItIsRefused()
    {
        for (var computer = 2; computer <= 4; computer++)
        {
            _ = _match.Join(computer);
        }

        _match.Run(1);

        var last = _match.Join(5);
        _match.Run(1);

        Assert.Equal(MultiplayerEndReason.HostIsFull, last.Client.EndReason);
        Assert.Equal(3, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void WhenNobodyAnswers_ThenTheClientStopsTrying()
    {
        _match.Network.LostShare = 1;
        var client = _match.Join(2);

        _match.Run(5.5);

        Assert.Equal(MultiplayerEndReason.NoAnswer, client.Client.EndReason);
    }

    [Fact]
    public void WhenAnAddressThatNeverAnswersAsksToJoin_ThenItGetsNoMoreBytesThanItSent()
    {
        var client = _match.Join(2);
        client.Send(_match.Network, TimeSpan.Zero);
        var join = Assert.Single(_match.Network.Sent);
        _match.Network.Sent.Clear();

        _match.Host.Receive([join], TimeSpan.Zero);
        _match.Host.Play(TimeSpan.FromSeconds(1));
        _match.Host.Send(_match.Network, TimeSpan.Zero);

        var answer = Assert.Single(_match.Network.Sent);
        Assert.True(answer.Bytes.Length <= join.Bytes.Length);
        Assert.Equal(0, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void WhenTheHostChangesItsWorldOutsideOfAStep_ThenClientsGetItAgain()
    {
        SetNetwork(0.1, 20, 60);
        var client = _match.Join(2);
        _match.Run(2);

        _match.Host.State++;
        _match.Run(2);

        Assert.Equal(2, client.WorldCount);
        Assert.Equal(MultiplayerStatus.Playing, client.Client.Status);
        Assert.InRange(_match.Host.StepCount - client.StepCount, 0, 10);
        AssertSameStates(client);
    }

    [Fact]
    public void WhenTheHostChangesItsWorldEachFrame_ThenClientsGetItNowAndThen()
    {
        var client = _match.Join(2);
        _match.Run(1);
        var worldCount = client.WorldCount;

        for (var i = 0; i < 60; i++)
        {
            _match.Host.State++;
            _match.RunFrame();
        }

        _match.Run(1);

        Assert.InRange(client.WorldCount - worldCount, 3, 6);
        Assert.Equal(MultiplayerStatus.Playing, client.Client.Status);
        Assert.Equal(_match.Host.States[client.StepCount], client.ConfirmedState);
    }

    [Fact]
    public void WhenSomeoneJoins_ThenTheOthersDoNotGetTheWorldAgain()
    {
        var first = _match.Join(2);
        _match.Run(12);

        var second = _match.Join(3);
        _match.Run(1);

        Assert.Equal(1, first.WorldCount);
        Assert.Equal(1, second.WorldCount);
        AssertSameStates(first);
        AssertSameStates(second);
    }

    [Fact]
    public void WhenAClientsStateIsNotTheHosts_ThenItIsRemovedAndBothLogTheStep()
    {
        var client = _match.Join(2);
        _match.Run(1.5);

        client.ConfirmedState++;
        _match.Run(1.5);

        Assert.Equal(MultiplayerEndReason.Desynced, client.Client.EndReason);
        Assert.Equal(0, _match.Host.Host.ClientCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("Player 2 desynced: its state after step 120", StringComparison.Ordinal));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("This game desynced: its state after step 120", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenAClientIsTooSlow_ThenItIsRemoved()
    {
        var client = _match.Join(2);
        _match.Run(1);

        client.IsSlow = true;
        _match.Run(12);

        Assert.Equal(MultiplayerEndReason.TooSlow, client.Client.EndReason);
    }

    [Fact]
    public void GivenAWorldOfManyPieces_WhenPacketsAreLost_ThenTheClientGetsItWhole()
    {
        SetNetwork(0.2, 20, 90);
        _match.Host.WorldLength = 700_000;
        var client = _match.Join(2);
        client.WorldLength = _match.Host.WorldLength;

        _match.Run(15);

        Assert.Equal(1, client.WorldCount);
        AssertSameStates(client);
    }

    [Fact]
    public void GivenAWorldThatTakesTooLongToSend_WhenAClientJoins_ThenItIsRemoved()
    {
        SetNetwork(0, 2000, 2000);
        _match.Host.WorldLength = MultiplayerRules.MostWorldBytes;
        var client = _match.Join(2);

        _match.Run(50);

        Assert.Equal(MultiplayerEndReason.TooSlow, client.Client.EndReason);
        Assert.Equal(0, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void GivenTheLargestWorld_WhenAClientJoins_ThenItGetsItWhole()
    {
        SetNetwork(0, 20, 60);
        _match.Host.WorldLength = MultiplayerRules.MostWorldBytes;
        var client = _match.Join(2);
        client.WorldLength = _match.Host.WorldLength;

        _match.Run(15);

        Assert.Equal(1, client.WorldCount);
        AssertSameStates(client);
    }

    [Fact]
    public void GivenAClientWithALargerWorld_WhenTheHostSendsASmallerOne_ThenTheClientGetsOnlyItsBytes()
    {
        var client = _match.Join(2);
        _match.Run(2);
        _match.Host.WorldLength = 5_000;
        client.WorldLength = _match.Host.WorldLength;
        _match.Host.State++;

        _match.Run(2);

        Assert.Equal(2, client.WorldCount);
        AssertSameStates(client);
    }

    [Theory]
    [InlineData(200, false)]
    [InlineData(10, true)]
    public void WhenStrangersFloodTheHost_ThenAClientPlaysOnAndASmallFloodLetsOthersJoin(int strangerCount, bool canJoin)
    {
        var first = _match.Join(2);
        _match.Run(1);
        var second = _match.Join(3);
        var join = _match.Network.GetFirstSent(sent => sent.From == first.Address);
        var flood = new MultiplayerTestPacket[strangerCount];
        for (var i = 0; i < flood.Length; i++)
        {
            flood[i] = join with { From = MultiplayerTestMatch.GetAddress(10 + i) };
        }

        for (var i = 0; i < 360; i++)
        {
            _match.Host.Receive(flood, _match.Now);
            _match.RunFrame();
        }

        Assert.Equal(MultiplayerStatus.Playing, first.Client.Status);
        Assert.InRange(_match.Host.StepCount - first.StepCount, 0, 3);
        Assert.Equal(canJoin, second.Client.Status == MultiplayerStatus.Playing);
    }

    [Fact]
    public void WhenStrangersWithAnotherVersionFloodTheHost_ThenFewLinesAreLogged()
    {
        _ = _match.Join(2, "2.0"u8);
        _match.Run(0.1);
        var join = _match.Network.Sent[0];

        for (var computer = 10; computer < 200; computer++)
        {
            _match.Host.Receive([join with { From = MultiplayerTestMatch.GetAddress(computer) }], _match.Now);
        }

        Assert.Single(LogMessages.Messages, static message => message.Contains("another version of the game", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAHeldButton_WhenTheWorldChanges_ThenTheHostLetsGoOfItUntilTheClientHasTheWorld()
    {
        SetNetwork(0, 50, 50);
        var client = _match.Join(2);
        client.Input = [Jump, 55];
        _match.Run(1);
        _match.Host.Steps.Clear();

        _match.Host.State++;
        _match.Run(1);

        Assert.Contains(_match.Host.Steps, static step => step.GetInput(1)[0] == 0);
        Assert.Equal(Jump, _match.Host.Steps[^1].GetInput(1)[0]);
    }

    [Fact]
    public void WhenAWorldsStepIsTooLarge_ThenTheClientDoesNotTakeIt()
    {
        const int stepStart = 17;
        const int smallWorldBytes = 1000;
        _match.Host.WorldLength = smallWorldBytes;
        var client = _match.Join(2);
        client.WorldLength = smallWorldBytes;
        _match.Run(1);
        var packet = _match.Network.GetFirstSent(static sent => sent.Bytes[4] == (byte)MultiplayerPacketType.World);
        var bytes = packet.Bytes.AsSpan().ToArray();
        bytes[13]++;
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(stepStart), long.MaxValue);

        client.Receive([packet with { Bytes = bytes }], _match.Now);
        client.Send(_match.Network, _match.Now);

        _match.Run(1);
        Assert.Equal(1, client.WorldCount);
        AssertSameStates(client);
    }

    [Fact]
    public void WhenTheWorldIsTooBig_ThenClientsAreRemoved()
    {
        _match.Host.WorldLength = MultiplayerRules.MostWorldBytes + 1;
        var client = _match.Join(2);

        _match.Run(1);

        Assert.Equal(MultiplayerEndReason.WorldTooBig, client.Client.EndReason);
        Assert.Equal(0, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void WhenPacketsAreCutOrChanged_ThenNoCheckFails()
    {
        const int roundCount = 20;
        const int headerBytes = 13;
        const int changedEnd = 80;
        var client = _match.Join(2);
        _match.Run(1);
        var packets = _match.Network.Sent.ToArray();
        var numbers = new MultiplayerTestNumbers();
        FailedChecks.Capture();

        for (var i = 0; i < roundCount * packets.Length; i++)
        {
            var packet = packets[i % packets.Length];
            var length = numbers.Next(0, 2) == 0 ? packet.Bytes.Length : numbers.Next(0, packet.Bytes.Length);
            var bytes = packet.Bytes.AsSpan(0, length).ToArray();
            if (length > headerBytes)
            {
                bytes[numbers.Next(headerBytes, Math.Min(length, changedEnd))] = (byte)numbers.Next(0, 256);
            }

            var game = packet.To == client.Address ? client : _match.Host;
            game.Receive([packet with { Bytes = bytes }], _match.Now);
            _match.RunFrame();
        }

        Assert.Empty(FailedChecks.Messages);
        Assert.Equal(MultiplayerStatus.Playing, client.Client.Status);
    }

    [Theory]
    [InlineData(1, 2, 60)]
    [InlineData(9, 2, 60)]
    [InlineData(4, 0, 60)]
    [InlineData(4, 17, 60)]
    [InlineData(4, 2, 0)]
    [InlineData(4, 2, 121)]
    public void WhenAnOptionIsOutOfRange_ThenItIsAnError(
        int playerCount,
        int inputBytes,
        int stepsPerSecond)
    {
        var options = new MultiplayerOptions
        {
            Version = "1.0"u8,
            PlayerCount = playerCount,
            InputBytes = inputBytes,
            StepsPerSecond = stepsPerSecond
        };

        var result = MultiplayerRules.Create(options, out _);

        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    private static int CountPresses(List<MultiplayerTestStep> steps)
    {
        var count = 0;
        for (var i = 1; i < steps.Count; i++)
        {
            count += steps[i].GetInput(1)[0] == Jump && steps[i - 1].GetInput(1)[0] != Jump ? 1 : 0;
        }

        return count;
    }

    private void SetNetwork(
        double lostShare,
        int shortestTrip,
        int longestTrip)
    {
        _match.Network.LostShare = lostShare;
        _match.Network.ShortestTrip = TimeSpan.FromMilliseconds(shortestTrip);
        _match.Network.LongestTrip = TimeSpan.FromMilliseconds(longestTrip);
    }

    private void AssertSameStates(MultiplayerTestGame client)
    {
        Assert.InRange(client.States.Count, 1, int.MaxValue);
        _match.AssertHostHadStates(client.States);
    }
}
