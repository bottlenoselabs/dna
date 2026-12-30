// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Net;
using System.Net.Sockets;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class UdpSocketTests
{
    [Theory]
    [InlineData(1201)]
    [InlineData(4000)]
    public void WhenAnotherProgramSendsAPacketThatIsTooBig_ThenOnlyTheNextOneArrives(int sizeBytes)
    {
        Span<byte> destination = stackalloc byte[UdpSocket.MostPacketBytes];
        using var program = new UdpClient();
        program.Connect(IPAddress.Loopback, _receiver.Port);

        _ = program.Send(new byte[sizeBytes]);
        _ = program.Send("next"u8);

        var packetBytes = Receive(destination, out _);
        Assert.True(destination[..packetBytes].SequenceEqual("next"u8));
    }
}
