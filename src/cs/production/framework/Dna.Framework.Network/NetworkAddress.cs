// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;
using JetBrains.Annotations;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct NetworkAddress : IEquatable<NetworkAddress>, IStringFormattable
{
    private const int PartCount = 4;
    private const int BitsPerPart = 8;

    internal NetworkAddress(uint ip, ushort port)
    {
        Ip = ip;
        Port = port;
    }

    public ushort Port { get; }

    public bool IsNone => Ip == 0 || Port == 0;

    internal uint Ip { get; }

    public static implicit operator StringFormatValue(in NetworkAddress value)
    {
        return StringFormatValue.From(in value);
    }

    public static bool operator ==(NetworkAddress left, NetworkAddress right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(NetworkAddress left, NetworkAddress right)
    {
        return !left.Equals(right);
    }

    public static bool TryParse(
        StringSpan text,
        ushort defaultPort,
        out NetworkAddress address)
    {
        address = default;
        var rest = text.AsUtf8();
        var ip = 0u;
        for (var part = 0; part < PartCount; part++)
        {
            var isSeparated = part == 0 || TryTake(ref rest, (byte)'.');
            if (!isSeparated || !TryTakeNumber(ref rest, byte.MaxValue, out var number))
            {
                return false;
            }

            ip = (ip << BitsPerPart) | (uint)number;
        }

        var port = (int)defaultPort;
        if (TryTake(ref rest, (byte)':') && !TryTakeNumber(ref rest, ushort.MaxValue, out port))
        {
            return false;
        }

        var parsed = new NetworkAddress(ip, (ushort)port);
        if (!rest.IsEmpty || parsed.IsNone)
        {
            return false;
        }

        address = parsed;
        return true;
    }

    [UnscopedRef]
    public StringFormatValue ToStringFormatValue()
    {
        return StringFormatValue.From(in this);
    }

    public int Write(
        Span<byte> destination,
        StringSpan format,
        out bool isWhole)
    {
        return Strings.Format(
            destination,
            "{0}.{1}.{2}.{3}:{4}"u8,
            5,
            (byte)(Ip >> 24),
            (byte)(Ip >> 16),
            (byte)(Ip >> 8),
            (byte)Ip,
            Port,
            default,
            out isWhole);
    }

    public bool Equals(NetworkAddress other)
    {
        return Ip == other.Ip && Port == other.Port;
    }

    private static bool TryTake(ref ReadOnlySpan<byte> text, byte character)
    {
        if (text.IsEmpty || text[0] != character)
        {
            return false;
        }

        text = text[1..];
        return true;
    }

    private static bool TryTakeNumber(
        ref ReadOnlySpan<byte> text,
        int maximum,
        out int number)
    {
        number = 0;
        var length = 0;
        while (length < text.Length && text[length] is >= (byte)'0' and <= (byte)'9')
        {
            number = (number * 10) + text[length] - '0';
            length++;
            if (number > maximum)
            {
                return false;
            }
        }

        var hasLeadingZero = length > 1 && text[0] == '0';
        text = text[length..];
        return length > 0 && !hasLeadingZero;
    }
}
