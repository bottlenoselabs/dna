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
    private const int WorldPieceStart = 29;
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
        var client = JoinAndPlay();
        var last = GetLastInputs(client);
        _match.Network.CutOff = client.Address;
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
    public void GivenAClientThatCameBack_WhenItsOldLeaveArrives_ThenItStays()
    {
        var client = JoinAndPlay();
        client.Client.Leave(MultiplayerEndReason.Left);
        _match.Run(0.1);
        var leave = _match.Network.GetLastSent(sent => sent.From == client.Address && IsType(sent, MultiplayerPacketType.Leave));
        _ = _match.Clients.Remove(client);
        client.Dispose();
        _ = JoinAndPlay();

        _match.Host.Receive([leave], _match.Now);

        Assert.Equal(1, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void WhenALeaveHasAnotherConnectionsNumber_ThenTheClientPlaysOn()
    {
        var client = JoinAndPlay();
        _match.Host.Host.RemoveAll(MultiplayerEndReason.Left);
        _match.Host.Send(_match.Network, _match.Now);
        var leave = _match.Network.GetLastSent(static sent => IsType(sent, MultiplayerPacketType.Leave));
        leave.Bytes[NumberStart]++;

        client.Receive([leave], _match.Now);

        Assert.Equal(MultiplayerStatus.Playing, client.Client.Status);
    }

    [Fact]
    public void WhenAStrangerRefusesAClient_ThenItStillJoins()
    {
        var other = _match.Join(3, "2.0"u8);
        _match.Run(0.1);
        var refusal = _match.Network.GetLastSent(static sent => IsType(sent, MultiplayerPacketType.Refusal));
        var client = _match.Join(2);

        client.Receive([refusal with { From = other.Address }], _match.Now);
        _match.Run(1);

        Assert.Equal(MultiplayerStatus.Playing, client.Client.Status);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(MultiplayerRules.MostWorldBytes + 1, false)]
    [InlineData(-1, false)]
    public void WhenAPacketSaysHowLargeTheWorldIs_ThenOnlyAnAllowedSizeIsLoaded(int worldBytes, bool isLoaded)
    {
        var client = JoinAndPlay();
        var world = CreateNextWorldPacket();
        if (worldBytes != 0)
        {
            BinaryPrimitives.WriteInt32LittleEndian(world.Bytes.AsSpan(WorldBytesStart), worldBytes);
        }

        client.Receive([world], _match.Now);
        client.Send(_match.Network, _match.Now);

        var loadingWorldId = BinaryPrimitives.ReadUInt32LittleEndian(GetLastInputs(client).Bytes.AsSpan(LoadingWorldIdStart));
        Assert.Equal(isLoaded ? 2u : 1u, loadingWorldId);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void WhenAWorldsPieceIsCut_ThenItIsStillMissing(int cutBytes, int firstMissingPiece)
    {
        var client = JoinAndPlay();
        var world = CreateNextWorldPacket();

        client.Receive([world with { Bytes = world.Bytes[..^cutBytes] }], _match.Now);
        client.Send(_match.Network, _match.Now);

        Assert.Equal(firstMissingPiece, BinaryPrimitives.ReadInt32LittleEndian(GetLastInputs(client).Bytes.AsSpan(FirstMissingPieceStart)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData((MultiplayerTestGame.WorldBytes / MultiplayerRules.WorldPieceBytes) + 1)]
    [InlineData(int.MaxValue)]
    public void WhenAWorldHasNoSuchPiece_ThenItIsNotTaken(int piece)
    {
        var client = JoinAndPlay();
        var world = CreateNextWorldPacket();
        BinaryPrimitives.WriteInt32LittleEndian(world.Bytes.AsSpan(WorldPieceStart), piece);

        client.Receive([world], _match.Now);
        client.Send(_match.Network, _match.Now);

        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(GetLastInputs(client).Bytes.AsSpan(FirstMissingPieceStart)));
    }

    [Fact]
    public void GivenAWorldThatIsLoading_WhenAPieceSaysThatItHasAnotherSize_ThenThePieceIsStillMissing()
    {
        var client = JoinAndPlay();
        var world = CreateNextWorldPacket();
        client.Receive([world with { Bytes = world.Bytes[..^1] }], _match.Now);
        BinaryPrimitives.WriteInt32LittleEndian(world.Bytes.AsSpan(WorldBytesStart), MultiplayerTestGame.WorldBytes + 1);

        client.Receive([world], _match.Now);
        client.Send(_match.Network, _match.Now);

        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(GetLastInputs(client).Bytes.AsSpan(FirstMissingPieceStart)));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void WhenAWorldsPiecesArrive_ThenItIsOnlyTakenWithItsLastOne(int missingCount, bool isTaken)
    {
        var client = JoinAndPlay();
        var pieces = new List<MultiplayerTestPacket>();
        foreach (var sent in _match.Network.Sent)
        {
            if (IsType(sent, MultiplayerPacketType.World) && !pieces.Exists(piece => GetWorldPiece(piece) == GetWorldPiece(sent)))
            {
                pieces.Add(sent);
            }
        }

        foreach (var piece in pieces)
        {
            piece.Bytes[WorldIdStart]++;
        }

        client.Receive(pieces[..^missingCount], _match.Now);

        Assert.Equal(isTaken, client.Client.TryTakeWorld(out _));
    }

    [Fact]
    public void WhenAClientSaysItIsAheadOfTheHost_ThenItStillGetsTheNextSteps()
    {
        var client = JoinAndPlay();
        var inputs = GetLastInputs(client);
        BinaryPrimitives.WriteInt64LittleEndian(inputs.Bytes.AsSpan(ReceivedStepStart), _match.Host.StepCount + 1000);
        BinaryPrimitives.WriteInt64LittleEndian(inputs.Bytes.AsSpan(PlayedStepStart), _match.Host.StepCount + 1000);

        _match.Host.Receive([inputs], _match.Now);
        _match.Run(1);

        Assert.InRange(_match.Host.StepCount - client.StepCount, 0, 3);
    }

    [Fact]
    public void WhenAClientsPacketsAreCut_ThenItCountsAsSilent()
    {
        var client = JoinAndPlay();
        var inputs = GetLastInputs(client);
        _match.Network.CutOff = client.Address;

        for (var i = 0; i < 6; i++)
        {
            _match.Run(1);
            _match.Host.Receive([inputs with { Bytes = inputs.Bytes[..FirstInputStart] }], _match.Now);
        }

        Assert.Equal(0, _match.Host.Host.ClientCount);
    }

    [Fact]
    public void WhenAStateHashIsOfAStepThatTheHostDidNotKeep_ThenTheClientStays()
    {
        var client = JoinAndPlay();
        var inputs = GetLastInputs(client);
        BinaryPrimitives.WriteInt64LittleEndian(inputs.Bytes.AsSpan(HashStepStart), MultiplayerTestMatch.StepsPerSecond + 1);
        inputs.Bytes[HashStart]++;

        _match.Host.Receive([inputs], _match.Now);

        Assert.Equal(1, _match.Host.Host.ClientCount);
    }

    private static bool IsType(MultiplayerTestPacket packet, MultiplayerPacketType type)
    {
        return packet.Bytes[TypeStart] == (byte)type;
    }

    private static int GetWorldPiece(MultiplayerTestPacket packet)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(packet.Bytes.AsSpan(WorldPieceStart));
    }

    private MultiplayerTestGame JoinAndPlay()
    {
        var client = _match.Join(2);
        _match.Run(1.5);
        return client;
    }

    private MultiplayerTestPacket GetLastInputs(MultiplayerTestGame client)
    {
        return _match.Network.GetLastSent(sent => sent.From == client.Address && IsType(sent, MultiplayerPacketType.Inputs));
    }

    private MultiplayerTestPacket CreateNextWorldPacket()
    {
        var world = _match.Network.GetFirstSent(static sent => IsType(sent, MultiplayerPacketType.World));
        world.Bytes[WorldIdStart]++;
        return world;
    }
}
