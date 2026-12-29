// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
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
        LogMessages.Release();
    }

    [Fact]
    public void WhenGuestsJoin_ThenEachIsAPlayerAndPlaysTheHostsSteps()
    {
        _match.Run(1);

        var first = _match.Join(2);
        _match.Run(1);
        var second = _match.Join(3);
        _match.Run(1);

        Assert.Equal(MultiplayerStatus.Playing, first.Guest.Status);
        Assert.Equal(1, first.Guest.Player);
        Assert.Equal(2, second.Guest.Player);
        Assert.Equal(2, _match.Host.Host.GuestCount);
        var last = _match.Host.Steps[^1];
        Assert.Equal([true, true, true, false], Enumerable.Range(0, 4).Select(last.IsPlaying));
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

        Assert.Equal(MultiplayerStatus.Playing, first.Guest.Status);
        Assert.Equal(MultiplayerStatus.Playing, second.Guest.Status);
        Assert.True(first.States.Count > 1000);
        AssertSameStates(first);
        AssertSameStates(second);
    }

    [Fact]
    public void GivenPacketsThatAreLostAndLate_WhenAGuestPressesForOneStep_ThenEachPressIsPlayedOnce()
    {
        SetNetwork(0.2, 20, 120);
        var guest = _match.Join(2);
        _match.Run(2);
        _match.Host.Steps.Clear();

        for (var i = 0; i < 1200; i++)
        {
            guest.Input = [i % 60 == 0 ? Jump : (byte)0, 0];
            _match.RunFrame();
        }

        guest.Input = [0, 0];
        _match.Run(1);

        Assert.Equal(CountPresses(guest.Steps), CountPresses(_match.Host.Steps));
        Assert.InRange(CountPresses(_match.Host.Steps), 17, 20);
    }

    [Fact]
    public void GivenALongPause_WhenTheNetworkIsBack_ThenTheGuestIsNoLongerLate()
    {
        SetNetwork(0, 20, 30);
        var guest = _match.Join(2);
        _match.Run(2);
        _match.Network.CutOff = guest.Address;
        _match.Run(2);
        var stepsBehind = _match.Host.StepCount - guest.StepCount;

        _match.Network.CutOff = default;
        _match.Run(3);
        guest.Input = [0, 77];
        _match.Run(0.2);

        Assert.True(stepsBehind > 100);
        Assert.InRange(_match.Host.StepCount - guest.StepCount, 0, 5);
        Assert.Equal(77, _match.Host.Steps[^1].GetInput(1)[1]);
        AssertSameStates(guest);
    }

    [Fact]
    public void GivenAHeldButton_WhenAGuestIsSilentForAMoment_ThenTheHostLetsGoOfItsButtonsOnly()
    {
        var guest = _match.Join(2);
        guest.Input = [Jump, 55];
        _match.Run(1);

        _match.Network.CutOff = guest.Address;
        _match.Run(0.2);
        var before = _match.Host.Steps[^1];
        _match.Run(0.2);

        Assert.Equal([Jump, 55], before.GetInput(1)[..2].ToArray());
        Assert.Equal([0, 55], _match.Host.Steps[^1].GetInput(1)[..2].ToArray());
    }

    [Fact]
    public void WhenAGuestIsSilentForLong_ThenBothEndAndTheHostPlaysOn()
    {
        var guest = _match.Join(2);
        _match.Run(1);

        _match.Network.CutOff = guest.Address;
        _match.Run(5.5);

        Assert.Equal(MultiplayerEndReason.LostConnection, guest.Guest.EndReason);
        Assert.Equal(0, _match.Host.Host.GuestCount);
        Assert.False(_match.Host.Steps[^1].IsPlaying(1));
    }

    [Fact]
    public void GivenAHostThatWasFrozen_WhenItGetsAGuestsPacket_ThenTheGuestStays()
    {
        var guest = _match.Join(2);
        _match.Run(1);
        var packet = _match.Network.Sent.Last(sent => sent.From == guest.Address);

        _match.Host.Receive([packet], TimeSpan.FromSeconds(7));

        Assert.Equal(1, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void WhenAGuestLeaves_ThenItIsNoLongerPlayingAndCanComeBack()
    {
        var guest = _match.Join(2);
        _match.Run(1);

        guest.Guest.Leave(MultiplayerEndReason.Left);
        _match.Run(0.1);
        var afterLeaving = _match.Host.Steps[^1];
        var again = _match.Join(2);
        _ = _match.Guests.Remove(guest);
        _match.Run(1);

        guest.Dispose();
        Assert.False(afterLeaving.IsPlaying(1));
        Assert.Equal(1, again.Guest.Player);
        Assert.True(_match.Host.Steps[^1].IsPlaying(1));
        AssertSameStates(again);
    }

    [Fact]
    public void WhenSomeoneElseJoinsAfterAGuestLeft_ThenTheyGetAPlaceNobodyHadBefore()
    {
        var guest = _match.Join(2);
        _match.Run(1);
        guest.Guest.Leave(MultiplayerEndReason.Left);
        _match.Run(0.1);

        var other = _match.Join(3);
        _match.Run(1);

        Assert.Equal(2, other.Guest.Player);
    }

    [Fact]
    public void WhenAGuestHasAnotherVersion_ThenItIsRefused()
    {
        var guest = _match.Join(2, "2.0"u8);

        _match.Run(1);

        Assert.Equal(MultiplayerEndReason.OtherVersion, guest.Guest.EndReason);
        Assert.Equal(0, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void GivenAFullMatch_WhenAnotherGuestJoins_ThenItIsRefused()
    {
        for (var computer = 2; computer <= 4; computer++)
        {
            _ = _match.Join(computer);
        }

        _match.Run(1);

        var last = _match.Join(5);
        _match.Run(1);

        Assert.Equal(MultiplayerEndReason.HostIsFull, last.Guest.EndReason);
        Assert.Equal(3, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void WhenNobodyAnswers_ThenTheGuestStopsTrying()
    {
        _match.Network.LostShare = 1;
        var guest = _match.Join(2);

        _match.Run(5.5);

        Assert.Equal(MultiplayerEndReason.NoAnswer, guest.Guest.EndReason);
    }

    [Fact]
    public void WhenAnAddressThatNeverAnswersAsksToJoin_ThenItGetsNoMoreBytesThanItSent()
    {
        var guest = _match.Join(2);
        guest.Send(_match.Network, TimeSpan.Zero);
        var join = _match.Network.Sent.Single();
        _match.Network.Sent.Clear();

        _match.Host.Receive([join], TimeSpan.Zero);
        _match.Host.Play(TimeSpan.FromSeconds(1));
        _match.Host.Send(_match.Network, TimeSpan.Zero);

        var answer = Assert.Single(_match.Network.Sent);
        Assert.True(answer.Bytes.Length <= join.Bytes.Length);
        Assert.Equal(0, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void WhenTheHostChangesItsWorldOutsideOfAStep_ThenGuestsGetItAgain()
    {
        SetNetwork(0.1, 20, 60);
        var guest = _match.Join(2);
        _match.Run(2);

        _match.Host.State++;
        _match.Run(2);

        Assert.Equal(2, guest.WorldCount);
        Assert.Equal(MultiplayerStatus.Playing, guest.Guest.Status);
        Assert.InRange(_match.Host.StepCount - guest.StepCount, 0, 10);
        AssertSameStates(guest);
    }

    [Fact]
    public void WhenTheHostChangesItsWorldEachFrame_ThenGuestsGetItNowAndThen()
    {
        var guest = _match.Join(2);
        _match.Run(1);
        var worldCount = guest.WorldCount;

        for (var i = 0; i < 60; i++)
        {
            _match.Host.State++;
            _match.RunFrame();
        }

        _match.Run(1);

        Assert.InRange(guest.WorldCount - worldCount, 3, 6);
        Assert.Equal(MultiplayerStatus.Playing, guest.Guest.Status);
        Assert.Equal(_match.Host.States[guest.StepCount], guest.State);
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
    public void WhenAGuestsStateIsNotTheHosts_ThenItIsRemovedAndBothLogTheStep()
    {
        var guest = _match.Join(2);
        _match.Run(1.5);

        guest.State++;
        _match.Run(1.5);

        Assert.Equal(MultiplayerEndReason.Desynced, guest.Guest.EndReason);
        Assert.Equal(0, _match.Host.Host.GuestCount);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("Player 2 desynced: its state after step 120", StringComparison.Ordinal));
        Assert.Contains(LogMessages.Messages, static message => message.Contains("This game desynced: its state after step 120", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenAGuestIsTooSlow_ThenItIsRemoved()
    {
        var guest = _match.Join(2);
        _match.Run(1);

        guest.IsSlow = true;
        _match.Run(12);

        Assert.Equal(MultiplayerEndReason.TooSlow, guest.Guest.EndReason);
    }

    [Fact]
    public void GivenAWorldOfManyPieces_WhenPacketsAreLost_ThenTheGuestGetsItWhole()
    {
        SetNetwork(0.2, 20, 90);
        _match.Host.WorldLength = 700_000;
        var guest = _match.Join(2);
        guest.WorldLength = _match.Host.WorldLength;

        _match.Run(15);

        Assert.Equal(1, guest.WorldCount);
        AssertSameStates(guest);
    }

    [Fact]
    public void GivenAWorldThatTakesTooLongToSend_WhenAGuestJoins_ThenItIsRemoved()
    {
        SetNetwork(0, 2000, 2000);
        _match.Host.WorldLength = MultiplayerRules.MostWorldBytes;
        var guest = _match.Join(2);

        _match.Run(50);

        Assert.Equal(MultiplayerEndReason.TooSlow, guest.Guest.EndReason);
        Assert.Equal(0, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void GivenTheLargestWorld_WhenAGuestJoins_ThenItGetsItWhole()
    {
        SetNetwork(0, 20, 60);
        _match.Host.WorldLength = MultiplayerRules.MostWorldBytes;
        var guest = _match.Join(2);
        guest.WorldLength = _match.Host.WorldLength;

        _match.Run(15);

        Assert.Equal(1, guest.WorldCount);
        AssertSameStates(guest);
    }

    [Theory]
    [InlineData(200, false)]
    [InlineData(10, true)]
    public void WhenStrangersFloodTheHost_ThenAGuestPlaysOnAndASmallFloodLetsOthersJoin(int strangerCount, bool canJoin)
    {
        var first = _match.Join(2);
        _match.Run(1);
        var second = _match.Join(3);
        var strangers = Enumerable.Range(10, strangerCount).Select(MultiplayerTestMatch.GetAddress).ToArray();
        var join = _match.Network.Sent.First(sent => sent.From == first.Address);

        for (var i = 0; i < 360; i++)
        {
            _match.Host.Receive(strangers.Select(stranger => join with { From = stranger }), _match.Now);
            _match.RunFrame();
        }

        Assert.Equal(MultiplayerStatus.Playing, first.Guest.Status);
        Assert.InRange(_match.Host.StepCount - first.StepCount, 0, 3);
        Assert.Equal(canJoin, second.Guest.Status == MultiplayerStatus.Playing);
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
    public void GivenAHeldButton_WhenTheWorldChanges_ThenTheHostLetsGoOfItUntilTheGuestHasTheWorld()
    {
        SetNetwork(0, 50, 50);
        var guest = _match.Join(2);
        guest.Input = [Jump, 55];
        _match.Run(1);
        _match.Host.Steps.Clear();

        _match.Host.State++;
        _match.Run(1);

        Assert.Contains(_match.Host.Steps, static step => step.GetInput(1)[0] == 0);
        Assert.Equal(Jump, _match.Host.Steps[^1].GetInput(1)[0]);
    }

    [Fact]
    public void WhenAWorldsStepIsTooLarge_ThenTheGuestDoesNotTakeIt()
    {
        const int stepStart = 17;
        const int smallWorldBytes = 1000;
        _match.Host.WorldLength = smallWorldBytes;
        var guest = _match.Join(2);
        guest.WorldLength = smallWorldBytes;
        _match.Run(1);
        var packet = _match.Network.Sent.First(static sent => sent.Bytes[4] == (byte)MultiplayerPacketType.World);
        var bytes = packet.Bytes.ToArray();
        bytes[13]++;
        _ = BitConverter.TryWriteBytes(bytes.AsSpan(stepStart), long.MaxValue);

        guest.Receive([packet with { Bytes = bytes }], _match.Now);
        guest.Send(_match.Network, _match.Now);

        _match.Run(1);
        Assert.Equal(1, guest.WorldCount);
        AssertSameStates(guest);
    }

    [Fact]
    public void WhenTheWorldIsTooBig_ThenGuestsAreRemoved()
    {
        _match.Host.WorldLength = MultiplayerRules.MostWorldBytes + 1;
        var guest = _match.Join(2);

        _match.Run(1);

        Assert.Equal(MultiplayerEndReason.WorldTooBig, guest.Guest.EndReason);
        Assert.Equal(0, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void WhenPacketsAreCutOrChanged_ThenNothingFails()
    {
        var guest = _match.Join(2);
        _match.Run(1);
        var numbers = new MultiplayerTestNumbers();
        var packets = _match.Network.Sent.ToArray();

        foreach (var packet in packets)
        {
            var bytes = packet.Bytes.AsSpan(0, numbers.Next(0, packet.Bytes.Length + 1)).ToArray();
            for (var i = 13; i < bytes.Length; i += numbers.Next(1, 40))
            {
                bytes[i] = (byte)numbers.Next(0, 256);
            }

            var changed = packet with { Bytes = bytes };
            var game = packet.To == guest.Address ? guest : _match.Host;
            game.Receive([changed], TimeSpan.FromSeconds(1));
        }

        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("Check failed", StringComparison.Ordinal));
        _match.Run(1);
        Assert.True(_match.Host.StepCount > 100);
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

    private static int CountPresses(List<MultiplayerStep> steps)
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

    private void AssertSameStates(MultiplayerTestGame guest)
    {
        Assert.NotEmpty(guest.States);
        Assert.All(guest.States, state => Assert.Equal(_match.Host.States[state.Key], state.Value));
    }
}
