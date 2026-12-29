// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct MultiplayerHost
{
    public void Send()
    {
        for (var i = 0; i < _clients.Count; i++)
        {
            ref var client = ref _clients[i];
            if (!client.IsConnected)
            {
                continue;
            }

            if (client.IsWorldLoaded && !_isWorldChanged && client.SentStep < StepCount)
            {
                SendSteps(i);
            }
            else if (Now >= client.LastSent + MultiplayerRules.ResendTime)
            {
                SendSteps(i);
            }

            if (!client.IsWorldLoaded && HasWorld && Now >= client.LastPieceSent + PieceTime)
            {
                SendPieces(ref client);
            }
        }
    }

    private readonly int GetPieceCount()
    {
        return (_world.Count + MultiplayerRules.WorldPieceBytes - 1) / MultiplayerRules.WorldPieceBytes;
    }

    private void SendSteps(int index)
    {
        ref var client = ref _clients[index];
        client.LastSent = Now;
        var hasSteps = client.IsWorldLoaded && !_isWorldChanged;
        var first = client.ReceivedStep + 1;
        var stepBytes = sizeof(byte) + sizeof(long) + (_rules.PlayerCount * _rules.InputBytes);
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        for (var packetIndex = 0; packetIndex < MostStepPacketsAtOnce; packetIndex++)
        {
            var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.Steps);
            writer.Write(client.Connection);
            writer.Write((byte)(index + 1));
            writer.Write(client.Inputs.End);
            writer.Write(client.WorldId);
            writer.Write(first);
            var room = (packet.Length - writer.Written.Length - sizeof(byte)) / stepBytes;
            var stepCount = hasSteps ? (int)Math.Min(StepCount - first + 1, Math.Min(room, byte.MaxValue)) : 0;
            writer.Write((byte)stepCount);
            for (var i = 0; i < stepCount; i++)
            {
                ref readonly var step = ref _steps.Get(first + i);
                writer.Write(step.Players);
                writer.Write(step.NextInputs[index + 1]);
                for (var player = 0; player < _rules.PlayerCount; player++)
                {
                    writer.Write(step.GetInput(player)[.._rules.InputBytes]);
                }
            }

            Outbox.Add(client.Address, writer.Written);
            first += stepCount;
            if (!hasSteps || first > StepCount)
            {
                break;
            }
        }

        if (hasSteps)
        {
            client.SentStep = StepCount;
        }
    }

    private void SendPieces(ref MultiplayerHostedClient client)
    {
        client.LastPieceSent = Now;
        var pieceCount = GetPieceCount();
        var sentCount = 0;
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        for (var i = 0; i < PiecesAhead && sentCount < MostPiecesAtOnce; i++)
        {
            var piece = client.FirstMissingPiece + i;
            if (piece >= pieceCount)
            {
                break;
            }

            ref var time = ref client.PieceTimes[piece % PiecesAhead];
            var isReceived = i > 0 && (client.LaterPieces & (1ul << (i - 1))) != 0;
            if (isReceived || Now < time + PieceResendTime)
            {
                continue;
            }

            time = Now;
            sentCount++;
            var writer = new MultiplayerPacketWriter(packet, MultiplayerPacketType.World);
            writer.Write(client.Connection);
            writer.Write(_worldId);
            writer.Write(_worldStep);
            writer.Write(_world.Count);
            writer.Write(piece);
            var start = piece * MultiplayerRules.WorldPieceBytes;
            var length = Math.Min(_world.Count - start, MultiplayerRules.WorldPieceBytes);
            writer.Write(_world.AsSpan().Slice(start, length));
            Outbox.Add(client.Address, writer.Written);
        }
    }
}
