// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerHost
{
    public void Receive(NetworkAddress from, ReadOnlySpan<byte> packet)
    {
        var reader = new BytesReader(packet);
        if (reader.Read<uint>() != MultiplayerPacket.Format)
        {
            return;
        }

        var type = reader.Read<MultiplayerPacketType>();
        var number = reader.Read<ulong>();
        if (reader.IsPastEnd)
        {
            return;
        }

        if (type == MultiplayerPacketType.Join)
        {
            var nonce = reader.Read<ulong>();
            ReceiveJoin(from, number, nonce, reader.Read(MultiplayerRules.VersionBytes));
            return;
        }

        var index = FindClient(from);
        if (index < 0 || _clients[index].Connection != number)
        {
            return;
        }

        if (type == MultiplayerPacketType.Leave)
        {
            Remove(index, MultiplayerEndReason.Left);
        }
        else if (type == MultiplayerPacketType.Inputs)
        {
            ReceiveInputs(index, reader);
        }
    }

    private readonly int FindClient(NetworkAddress address)
    {
        for (var i = 0; i < _clients.Count; i++)
        {
            if (_clients[i].IsConnected && _clients[i].Address == address)
            {
                return i;
            }
        }

        return -1;
    }

    private void ReceiveJoin(
        NetworkAddress from,
        ulong number,
        ulong nonce,
        ReadOnlySpan<byte> version)
    {
        if (version.IsEmpty)
        {
            return;
        }

        if (!version.SequenceEqual(_rules.Version[..]))
        {
            if (Now >= _nextRefusalLogged)
            {
                _nextRefusalLogged = Now + RefusalLogTime;
                Log.Warning("{0} couldn't join, because it has another version of the game."u8, from);
            }

            Refuse(from, MultiplayerEndReason.OtherVersion);
            return;
        }

        var index = FindClient(from);
        if (index >= 0 && _clients[index].Connection == number)
        {
            return;
        }

        var address = ((ulong)from.Ip << 16) | from.Port;
        var expected = _key.GetHash(address, nonce);
        if (number != expected)
        {
            Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
            var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Question);
            writer.Write(expected);
            Answer(from, writer.Written);
            return;
        }

        if (index >= 0)
        {
            Remove(index, MultiplayerEndReason.LostConnection);
        }

        index = FindPlace(from);
        if (index < 0)
        {
            Refuse(from, MultiplayerEndReason.HostIsFull);
            return;
        }

        ref var client = ref _clients[index];
        client = new MultiplayerHostedClient
        {
            IsConnected = true,
            Address = from,
            Connection = number,
            LastHeard = Now,
            LastInTime = Now,
            LastSent = TimeSpan.MinValue,
            LastPieceSent = TimeSpan.MinValue
        };
        client.StartWorld();
        ClientCount++;
        Log.Info("Player {0} joined from {1}."u8, index + 2, from);
    }

    private readonly int FindPlace(NetworkAddress address)
    {
        var place = -1;
        for (var i = _clients.Count - 1; i >= 0; i--)
        {
            ref readonly var client = ref _clients[i];
            if (client.IsConnected)
            {
                continue;
            }

            if (client.Address.Ip == address.Ip)
            {
                return i;
            }

            var isPlaceUsed = place >= 0 && !_clients[place].Address.IsNone;
            if (place < 0 || client.Address.IsNone || isPlaceUsed)
            {
                place = i;
            }
        }

        return place;
    }

    private void Refuse(NetworkAddress address, MultiplayerEndReason reason)
    {
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Refusal);
        writer.Write((byte)reason);
        writer.Write(_rules.Version[..]);
        Answer(address, writer.Written);
    }

    private void Answer(NetworkAddress address, ReadOnlySpan<byte> packet)
    {
        if (Outbox.Count < MostAnswersAtOnce)
        {
            Outbox.Add(address, packet);
        }
    }

    private void ReceiveInputs(int index, scoped BytesReader reader)
    {
        var worldId = reader.Read<uint>();
        var receivedStep = reader.Read<long>();
        var playedStep = reader.Read<long>();
        var loadingWorldId = reader.Read<uint>();
        var firstMissingPiece = reader.Read<int>();
        var laterPieces = reader.Read<ulong>();
        var hashStep = reader.Read<long>();
        var hash = reader.Read<ulong>();
        var firstInput = reader.Read<long>();
        var inputCount = reader.Read<byte>();
        var inputs = reader.Read(inputCount * _rules.InputBytes);
        if (reader.IsPastEnd || worldId > _worldId || playedStep < 0 || playedStep > receivedStep || receivedStep > StepCount)
        {
            return;
        }

        ref var client = ref _clients[index];
        client.LastHeard = Now;
        AddInputs(ref client, firstInput, inputs);
        if (loadingWorldId == _worldId && firstMissingPiece > client.FirstMissingPiece && firstMissingPiece <= GetPieceCount())
        {
            MovePieces(ref client, firstMissingPiece);
        }

        if (loadingWorldId == _worldId && firstMissingPiece == client.FirstMissingPiece)
        {
            client.LaterPieces |= laterPieces;
        }

        if (worldId == 0 || worldId < client.WorldId || worldId < _changedWorldId)
        {
            return;
        }

        if (worldId > client.WorldId || !client.IsWorldLoaded)
        {
            client.WorldId = worldId;
            client.IsWorldLoaded = true;
            client.IsPlaying = true;
            client.ReceivedStep = receivedStep;
            client.PlayedStep = playedStep;
            client.LastInTime = Now;
        }

        client.ReceivedStep = Math.Max(client.ReceivedStep, receivedStep);
        client.PlayedStep = Math.Max(client.PlayedStep, playedStep);
        CheckStateHash(index, hashStep, hash);
    }

    private readonly void AddInputs(
        ref MultiplayerHostedClient client,
        long firstInput,
        ReadOnlySpan<byte> bytes)
    {
        ref var inputs = ref client.Inputs;
        while (!bytes.IsEmpty && firstInput <= inputs.End)
        {
            if (firstInput == inputs.End)
            {
                if (inputs.Count == MultiplayerInputs.Capacity)
                {
                    inputs.RemoveBefore(inputs.First + 1);
                }

                _ = inputs.TryAdd(bytes[.._rules.InputBytes]);
            }

            bytes = bytes[_rules.InputBytes..];
            firstInput++;
        }
    }

    private void CheckStateHash(
        int index,
        long step,
        ulong hash)
    {
        if (step <= 0)
        {
            return;
        }

        var hosts = _stateHashes[(int)(step / _rules.StepsPerSecond % StateHashCount)];
        if (hosts.Step == step && hosts.Hash != hash)
        {
            Log.Error("Player {0} desynced: its state after step {1} isn't the host's."u8, index + 2, step);
            Remove(index, MultiplayerEndReason.Desynced);
        }
    }

    private static void MovePieces(ref MultiplayerHostedClient client, int firstMissingPiece)
    {
        var movedCount = Math.Min(firstMissingPiece - client.FirstMissingPiece, PiecesAhead);
        for (var i = 0; i < movedCount; i++)
        {
            client.PieceTimes[(client.FirstMissingPiece + i) % PiecesAhead] = TimeSpan.MinValue;
        }

        client.FirstMissingPiece = firstMissingPiece;
        client.LaterPieces = 0;
    }
}
