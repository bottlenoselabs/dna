// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerClient
{
    private const long MostStep = long.MaxValue / 2;

    public void Receive(NetworkAddress from, ReadOnlySpan<byte> packet)
    {
        var reader = new BytesReader(packet);
        if (from != _host || Status == MultiplayerStatus.Ended || reader.Read<uint>() != MultiplayerPacket.Format)
        {
            return;
        }

        var type = reader.Read<MultiplayerPacketType>();
        if (type == MultiplayerPacketType.Refusal)
        {
            ReceiveRefusal(reader);
            return;
        }

        var number = reader.Read<ulong>();
        if (reader.IsPastEnd || number == 0)
        {
            return;
        }

        if (type == MultiplayerPacketType.Question)
        {
            ReceiveQuestion(number);
            return;
        }

        if (number != _connection)
        {
            return;
        }

        switch (type)
        {
            case MultiplayerPacketType.Steps:
                ReceiveSteps(reader);
                break;
            case MultiplayerPacketType.World:
                ReceiveWorld(reader);
                break;
            case MultiplayerPacketType.Leave:
                ReceiveLeave(reader);
                break;
        }
    }

    private static bool IsReason(MultiplayerEndReason reason)
    {
        return reason is > MultiplayerEndReason.None and <= MultiplayerEndReason.WorldUnreadable;
    }

    private void ReceiveRefusal(scoped BytesReader reader)
    {
        var reason = (MultiplayerEndReason)reader.Read<byte>();
        var version = reader.Read(MultiplayerRules.VersionBytes);
        if (Player != 0 || reader.IsPastEnd || !IsReason(reason))
        {
            return;
        }

        if (reason == MultiplayerEndReason.OtherVersion)
        {
            Log.Error("The host has version {0}, and this game is {1}."u8, version.TrimEnd((byte)0), _rules.Version[..].TrimEnd((byte)0));
        }

        Finish(reason);
    }

    private void ReceiveQuestion(ulong number)
    {
        if (Player != 0 || number == _connection)
        {
            return;
        }

        _connection = number;
        _lastHeard = Now;
        _isSendingDue = true;
    }

    private void ReceiveLeave(scoped BytesReader reader)
    {
        var reason = (MultiplayerEndReason)reader.Read<byte>();
        if (!IsReason(reason))
        {
            return;
        }

        if (reason == MultiplayerEndReason.Desynced)
        {
            Log.Error("This game desynced: its state after step {0} isn't the host's."u8, _stateHash.Step);
        }

        Finish(reason);
    }

    private void ReceiveSteps(scoped BytesReader reader)
    {
        var player = reader.Read<byte>();
        var confirmedInput = reader.Read<long>();
        var worldId = reader.Read<uint>();
        var firstStep = reader.Read<long>();
        var stepCount = reader.Read<byte>();
        if (reader.IsPastEnd || player == 0 || player >= _rules.PlayerCount)
        {
            return;
        }

        _lastHeard = Now;
        if (Player == 0)
        {
            Player = player;
            Status = MultiplayerStatus.Loading;
            _isSendingDue = true;
        }

        _inputs.RemoveBefore(confirmedInput);
        if (worldId == 0 || worldId != _worldId || firstStep < 0)
        {
            return;
        }

        for (var i = 0; i < stepCount; i++)
        {
            var players = reader.Read<byte>();
            var inputs = reader.Read(_rules.PlayerCount * _rules.InputBytes);
            if (reader.IsPastEnd || _receivedStep - StepCount >= _steps.Capacity)
            {
                return;
            }

            if (firstStep + i == _receivedStep + 1)
            {
                AddStep(players, inputs);
            }
        }
    }

    private void AddStep(byte players, ReadOnlySpan<byte> inputs)
    {
        _receivedStep++;
        ref var step = ref _steps.Get(_receivedStep);
        step = default;
        step.Players = players;
        for (var player = 0; player < _rules.PlayerCount; player++)
        {
            inputs.Slice(player * _rules.InputBytes, _rules.InputBytes).CopyTo(step.Inputs[player][..]);
        }
    }

    private void ReceiveWorld(scoped BytesReader reader)
    {
        var worldId = reader.Read<uint>();
        var step = reader.Read<long>();
        var worldBytes = reader.Read<int>();
        var piece = reader.Read<int>();
        if (reader.IsPastEnd || Player == 0 || step is < 0 or > MostStep || worldBytes is < 1 or > MultiplayerRules.MostWorldBytes)
        {
            return;
        }

        if (worldId <= _worldId || worldId < _loadingWorldId)
        {
            return;
        }

        _lastHeard = Now;
        if (worldId > _loadingWorldId)
        {
            _loadingWorldId = worldId;
            _loadingStep = step;
            _firstMissingPiece = 0;
            _laterPieces = 0;
            SetWorldBytes(worldBytes);
        }

        _isSendingDue = true;
        var offset = piece - (long)_firstMissingPiece;
        if (worldBytes != _world.Count || offset is < 0 or > MultiplayerHost.PiecesAhead || piece >= GetPieceCount(worldBytes))
        {
            return;
        }

        var start = piece * MultiplayerRules.WorldPieceBytes;
        var length = Math.Min(worldBytes - start, MultiplayerRules.WorldPieceBytes);
        if (reader.Rest.Length != length)
        {
            return;
        }

        reader.Rest.CopyTo(_world.AsSpan()[start..]);
        AddPiece((int)offset);
    }

    private void AddPiece(int offset)
    {
        if (offset > 0)
        {
            _laterPieces |= 1ul << (offset - 1);
            return;
        }

        var isNextReceived = true;
        while (isNextReceived)
        {
            _firstMissingPiece++;
            isNextReceived = (_laterPieces & 1) != 0;
            _laterPieces >>= 1;
        }
    }

    private void SetWorldBytes(int worldBytes)
    {
        Span<byte> empty = stackalloc byte[MultiplayerRules.WorldPieceBytes];
        empty.Clear();
        _world.Clear();
        while (_world.Count < worldBytes)
        {
            _ = _world.AddRange(empty[..Math.Min(worldBytes - _world.Count, empty.Length)]);
        }
    }
}
