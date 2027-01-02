// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct MatchReplayGame : IApp
{
    public static List<int> PacketFrames { get; } = [];

    public static int Run()
    {
        PacketFrames.Clear();
        var frameNumber = 0;
        Span<byte> packet = stackalloc byte[UdpSocket.MostPacketBytes];
        while (App.BeginFrame(out var frame))
        {
            frameNumber++;
            while (Multiplayer.MatchReplay.TryReadPacket(packet, out _, out _))
            {
                PacketFrames.Add(frameNumber);
            }

            frame.End();
        }

        return 0;
    }
}
