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

        var index = FindGuest(from);
        if (index < 0 || _guests[index].Connection != number)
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

    private readonly int FindGuest(NetworkAddress address)
    {
        for (var i = 0; i < _guests.Count; i++)
        {
            if (_guests[i].IsConnected && _guests[i].Address == address)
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

        var index = FindGuest(from);
        if (index >= 0 && _guests[index].Connection == number)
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

        ref var guest = ref _guests[index];
        guest = new MultiplayerHostedGuest
        {
            IsConnected = true,
            Address = from,
            Connection = number,
            LastHeard = Now,
            LastInTime = Now,
            LastSent = TimeSpan.MinValue,
            LastPieceSent = TimeSpan.MinValue
        };
        guest.StartWorld();
        GuestCount++;
        Log.Info("Player {0} joined from {1}."u8, index + 2, from);
    }

    private readonly int FindPlace(NetworkAddress address)
    {
        var place = -1;
        for (var i = _guests.Count - 1; i >= 0; i--)
        {
            ref readonly var guest = ref _guests[i];
            if (guest.IsConnected)
            {
                continue;
            }

            if (guest.Address.Ip == address.Ip)
            {
                return i;
            }

            var isPlaceUsed = place >= 0 && !_guests[place].Address.IsNone;
            if (place < 0 || guest.Address.IsNone || isPlaceUsed)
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

        ref var guest = ref _guests[index];
        guest.LastHeard = Now;
        AddInputs(ref guest, firstInput, inputs);
        if (loadingWorldId == _worldId && firstMissingPiece > guest.FirstMissingPiece && firstMissingPiece <= GetPieceCount())
        {
            MovePieces(ref guest, firstMissingPiece);
        }

        if (loadingWorldId == _worldId && firstMissingPiece == guest.FirstMissingPiece)
        {
            guest.LaterPieces |= laterPieces;
        }

        if (worldId == 0 || worldId < guest.WorldId || worldId < _changedWorldId)
        {
            return;
        }

        if (worldId > guest.WorldId || !guest.IsWorldLoaded)
        {
            guest.WorldId = worldId;
            guest.IsWorldLoaded = true;
            guest.IsPlaying = true;
            guest.ReceivedStep = receivedStep;
            guest.PlayedStep = playedStep;
            guest.LastInTime = Now;
        }

        guest.ReceivedStep = Math.Max(guest.ReceivedStep, receivedStep);
        guest.PlayedStep = Math.Max(guest.PlayedStep, playedStep);
        CheckStateHash(index, hashStep, hash);
    }

    private readonly void AddInputs(
        ref MultiplayerHostedGuest guest,
        long firstInput,
        ReadOnlySpan<byte> bytes)
    {
        ref var inputs = ref guest.Inputs;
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

    private static void MovePieces(ref MultiplayerHostedGuest guest, int firstMissingPiece)
    {
        var movedCount = Math.Min(firstMissingPiece - guest.FirstMissingPiece, PiecesAhead);
        for (var i = 0; i < movedCount; i++)
        {
            guest.PieceTimes[(guest.FirstMissingPiece + i) % PiecesAhead] = TimeSpan.MinValue;
        }

        guest.FirstMissingPiece = firstMissingPiece;
        guest.LaterPieces = 0;
    }
}
