// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class NetworkAddressTests
{
    private const ushort DefaultPort = 7777;

    [Theory]
    [InlineData("192.168.1.5", 0xC0A80105, 7777)]
    [InlineData("127.0.0.1:1", 0x7F000001, 1)]
    [InlineData("255.255.255.255:65535", 0xFFFFFFFF, 65535)]
    public void WhenAnAddressIsParsed_ThenItHasItsIpAndPort(
        string text,
        uint ip,
        int port)
    {
        var isParsed = NetworkAddress.TryParse(Encoding.UTF8.GetBytes(text), DefaultPort, out var address);

        Assert.True(isParsed);
        Assert.Equal(ip, address.Ip);
        Assert.Equal(port, (int)address.Port);
        Assert.False(address.IsNone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.2.3")]
    [InlineData("1.2.3.")]
    [InlineData("1.2.3.4.5")]
    [InlineData("1..3.4")]
    [InlineData("1.2.3.256")]
    [InlineData("1.2.3.4294967297")]
    [InlineData("1.2.3.04")]
    [InlineData("1.2.3.-4")]
    [InlineData(" 1.2.3.4")]
    [InlineData("1.2.3.4 ")]
    [InlineData("1.2.3.4:")]
    [InlineData("1.2.3.4:0")]
    [InlineData("1.2.3.4:65536")]
    [InlineData("1.2.3.4:4294967297")]
    [InlineData("0.0.0.0")]
    [InlineData("localhost")]
    [InlineData("::1")]
    public void WhenTextThatIsNoAddressIsParsed_ThenTheAddressIsNone(string text)
    {
        var isParsed = NetworkAddress.TryParse(Encoding.UTF8.GetBytes(text), DefaultPort, out var address);

        Assert.False(isParsed);
        Assert.True(address.IsNone);
    }

    [Fact]
    public void WhenAnAddressIsWritten_ThenItReadsAsItWasTyped()
    {
        Span<byte> destination = stackalloc byte[32];
        _ = NetworkAddress.TryParse("192.168.1.5:80"u8, DefaultPort, out var address);

        var length = address.Write(destination, default, out var isWhole);

        Assert.True(isWhole);
        Assert.True(destination[..length].SequenceEqual("192.168.1.5:80"u8));
    }

    [Fact]
    public void WhenAddressesAreCompared_ThenOnlyTheSameIpAndPortAreEqual()
    {
        var address = new NetworkAddress(1, 2);

        Assert.True(address == new NetworkAddress(1, 2));
        Assert.True(address != new NetworkAddress(1, 3));
        Assert.True(address != new NetworkAddress(2, 2));
        Assert.True(default(NetworkAddress).IsNone);
    }
}
