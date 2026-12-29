// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerHost
{
    public void Send()
    {
        for (var i = 0; i < _guests.Count; i++)
        {
            ref var guest = ref _guests[i];
            if (!guest.IsConnected)
            {
                continue;
            }

            if (guest.IsWorldLoaded && !_isWorldChanged && guest.SentStep < StepCount)
            {
                SendSteps(i);
            }
            else if (Now >= guest.LastSent + MultiplayerRules.ResendTime)
            {
                SendSteps(i);
            }

            if (!guest.IsWorldLoaded && HasWorld && Now >= guest.LastPieceSent + PieceTime)
            {
                SendPieces(ref guest);
            }
        }
    }

    private readonly int GetPieceCount()
    {
        return (_world.Count + MultiplayerRules.WorldPieceBytes - 1) / MultiplayerRules.WorldPieceBytes;
    }

    private void SendSteps(int index)
    {
        ref var guest = ref _guests[index];
        guest.LastSent = Now;
        var hasSteps = guest.IsWorldLoaded && !_isWorldChanged;
        var first = guest.ReceivedStep + 1;
        var stepBytes = sizeof(byte) + (_rules.PlayerCount * _rules.InputBytes);
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        for (var packetIndex = 0; packetIndex < MostStepPacketsAtOnce; packetIndex++)
        {
            var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Steps);
            writer.Write(guest.Connection);
            writer.Write((byte)(index + 1));
            writer.Write(guest.Inputs.End);
            writer.Write(guest.WorldId);
            writer.Write(first);
            var room = (packet.Length - writer.Written.Length - sizeof(byte)) / stepBytes;
            var stepCount = hasSteps ? (int)Math.Min(StepCount - first + 1, Math.Min(room, byte.MaxValue)) : 0;
            writer.Write((byte)stepCount);
            for (var i = 0; i < stepCount; i++)
            {
                ref readonly var step = ref _steps.Get(first + i);
                writer.Write(step.Players);
                for (var player = 0; player < _rules.PlayerCount; player++)
                {
                    writer.Write(step.GetInput(player)[.._rules.InputBytes]);
                }
            }

            Outbox.Add(guest.Address, writer.Written);
            first += stepCount;
            if (!hasSteps || first > StepCount)
            {
                break;
            }
        }

        if (hasSteps)
        {
            guest.SentStep = StepCount;
        }
    }

    private void SendPieces(ref MultiplayerHostedGuest guest)
    {
        guest.LastPieceSent = Now;
        var pieceCount = GetPieceCount();
        var sentCount = 0;
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        for (var i = 0; i < PiecesAhead && sentCount < MostPiecesAtOnce; i++)
        {
            var piece = guest.FirstMissingPiece + i;
            if (piece >= pieceCount)
            {
                break;
            }

            ref var time = ref guest.PieceTimes[piece % PiecesAhead];
            var isReceived = i > 0 && (guest.LaterPieces & (1ul << (i - 1))) != 0;
            if (isReceived || Now < time + PieceResendTime)
            {
                continue;
            }

            time = Now;
            sentCount++;
            var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.World);
            writer.Write(guest.Connection);
            writer.Write(_worldId);
            writer.Write(_worldStep);
            writer.Write(_world.Count);
            writer.Write(piece);
            var start = piece * MultiplayerRules.WorldPieceBytes;
            var length = Math.Min(_world.Count - start, MultiplayerRules.WorldPieceBytes);
            writer.Write(_world.AsSpan().Slice(start, length));
            Outbox.Add(guest.Address, writer.Written);
        }
    }
}
