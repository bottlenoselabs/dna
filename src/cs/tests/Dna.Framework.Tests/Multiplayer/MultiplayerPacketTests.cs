// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerPacketTests : IDisposable
{
    private const byte Jump = 1;
    private const int TypeStart = 4;
    private const int NumberStart = 5;
    private const int WorldIdStart = 13;
    private const int WorldBytesStart = 25;
    private const int ReceivedStepStart = 17;
    private const int PlayedStepStart = 25;
    private const int LoadingWorldIdStart = 33;
    private const int FirstMissingPieceStart = 37;
    private const int HashStepStart = 49;
    private const int HashStart = 57;
    private const int FirstInputStart = 65;
    private const int InputCountStart = 73;

    private readonly MultiplayerTestMatch _match = new();

    public MultiplayerPacketTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        _match.Dispose();
        LogMessages.Release();
    }

    [Fact]
    public void WhenManyInputsArriveAtOnce_ThenAShortPressAmongThemIsPlayed()
    {
        const int inputCount = 30;
        var guest = JoinAndPlay();
        var last = GetLastInputs(guest);
        _match.Network.CutOff = guest.Address;
        var bytes = new byte[InputCountStart + 1 + (inputCount * MultiplayerTestGame.InputBytes)];
        last.Bytes.AsSpan(0, FirstInputStart).CopyTo(bytes);
        var firstInput = BinaryPrimitives.ReadInt64LittleEndian(last.Bytes.AsSpan(FirstInputStart)) + last.Bytes[InputCountStart];
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(FirstInputStart), firstInput);
        bytes[InputCountStart] = inputCount;
        bytes[InputCountStart + 1 + (inputCount / 2 * MultiplayerTestGame.InputBytes)] = Jump;
        _match.Host.Steps.Clear();

        _match.Host.Receive([last, last with { Bytes = bytes }], _match.Now);
        _match.Run(0.2);

        Assert.Single(_match.Host.Steps, static step => step.GetInput(1)[0] == Jump);
    }

    [Fact]
    public void GivenAGuestThatCameBack_WhenItsOldLeaveArrives_ThenItStays()
    {
        var guest = JoinAndPlay();
        guest.Guest.Leave(MultiplayerEndReason.Left);
        _match.Run(0.1);
        var leave = _match.Network.Sent.Last(sent => sent.From == guest.Address && IsType(sent, MultiplayerPacketType.Leave));
        _ = _match.Guests.Remove(guest);
        guest.Dispose();
        _ = JoinAndPlay();

        _match.Host.Receive([leave], _match.Now);

        Assert.Equal(1, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void WhenALeaveHasAnotherConnectionsNumber_ThenTheGuestPlaysOn()
    {
        var guest = JoinAndPlay();
        _match.Host.Host.RemoveAll(MultiplayerEndReason.Left);
        _match.Host.Send(_match.Network, _match.Now);
        var leave = _match.Network.Sent.Last(static sent => IsType(sent, MultiplayerPacketType.Leave));
        leave.Bytes[NumberStart]++;

        guest.Receive([leave], _match.Now);

        Assert.Equal(MultiplayerStatus.Playing, guest.Guest.Status);
    }

    [Fact]
    public void WhenAStrangerRefusesAGuest_ThenItStillJoins()
    {
        var other = _match.Join(3, "2.0"u8);
        _match.Run(0.1);
        var refusal = _match.Network.Sent.Last(static sent => IsType(sent, MultiplayerPacketType.Refusal));
        var guest = _match.Join(2);

        guest.Receive([refusal with { From = other.Address }], _match.Now);
        _match.Run(1);

        Assert.Equal(MultiplayerStatus.Playing, guest.Guest.Status);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(MultiplayerRules.MostWorldBytes + 1, false)]
    [InlineData(-1, false)]
    public void WhenAPacketSaysHowLargeTheWorldIs_ThenOnlyAnAllowedSizeIsLoaded(int worldBytes, bool isLoaded)
    {
        var guest = JoinAndPlay();
        var world = CreateNextWorldPacket();
        if (worldBytes != 0)
        {
            BinaryPrimitives.WriteInt32LittleEndian(world.Bytes.AsSpan(WorldBytesStart), worldBytes);
        }

        guest.Receive([world], _match.Now);
        guest.Send(_match.Network, _match.Now);

        var loadingWorldId = BinaryPrimitives.ReadUInt32LittleEndian(GetLastInputs(guest).Bytes.AsSpan(LoadingWorldIdStart));
        Assert.Equal(isLoaded ? 2u : 1u, loadingWorldId);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void WhenAWorldsPieceIsCut_ThenItIsStillMissing(int cutBytes, int firstMissingPiece)
    {
        var guest = JoinAndPlay();
        var world = CreateNextWorldPacket();

        guest.Receive([world with { Bytes = world.Bytes[..^cutBytes] }], _match.Now);
        guest.Send(_match.Network, _match.Now);

        Assert.Equal(firstMissingPiece, BinaryPrimitives.ReadInt32LittleEndian(GetLastInputs(guest).Bytes.AsSpan(FirstMissingPieceStart)));
    }

    [Fact]
    public void WhenAGuestSaysItIsAheadOfTheHost_ThenItStillGetsTheNextSteps()
    {
        var guest = JoinAndPlay();
        var inputs = GetLastInputs(guest);
        BinaryPrimitives.WriteInt64LittleEndian(inputs.Bytes.AsSpan(ReceivedStepStart), _match.Host.StepCount + 1000);
        BinaryPrimitives.WriteInt64LittleEndian(inputs.Bytes.AsSpan(PlayedStepStart), _match.Host.StepCount + 1000);

        _match.Host.Receive([inputs], _match.Now);
        _match.Run(1);

        Assert.InRange(_match.Host.StepCount - guest.StepCount, 0, 3);
    }

    [Fact]
    public void WhenAGuestsPacketsAreCut_ThenItCountsAsSilent()
    {
        var guest = JoinAndPlay();
        var inputs = GetLastInputs(guest);
        _match.Network.CutOff = guest.Address;

        for (var i = 0; i < 6; i++)
        {
            _match.Run(1);
            _match.Host.Receive([inputs with { Bytes = inputs.Bytes[..FirstInputStart] }], _match.Now);
        }

        Assert.Equal(0, _match.Host.Host.GuestCount);
    }

    [Fact]
    public void WhenAStateHashIsOfAStepThatTheHostDidNotKeep_ThenTheGuestStays()
    {
        var guest = JoinAndPlay();
        var inputs = GetLastInputs(guest);
        BinaryPrimitives.WriteInt64LittleEndian(inputs.Bytes.AsSpan(HashStepStart), MultiplayerTestMatch.StepsPerSecond + 1);
        inputs.Bytes[HashStart]++;

        _match.Host.Receive([inputs], _match.Now);

        Assert.Equal(1, _match.Host.Host.GuestCount);
    }

    private static bool IsType(MultiplayerTestPacket packet, MultiplayerPacketType type)
    {
        return packet.Bytes[TypeStart] == (byte)type;
    }

    private MultiplayerTestGame JoinAndPlay()
    {
        var guest = _match.Join(2);
        _match.Run(1.5);
        return guest;
    }

    private MultiplayerTestPacket GetLastInputs(MultiplayerTestGame guest)
    {
        return _match.Network.Sent.Last(sent => sent.From == guest.Address && IsType(sent, MultiplayerPacketType.Inputs));
    }

    private MultiplayerTestPacket CreateNextWorldPacket()
    {
        var world = _match.Network.Sent.First(static sent => IsType(sent, MultiplayerPacketType.World));
        world.Bytes[WorldIdStart]++;
        return world;
    }
}
