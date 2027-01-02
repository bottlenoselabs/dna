// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class InputText
{
    public const int MaximumMatchLineLength = MaximumLineLength + (2 * UdpSocket.MostPacketBytes);

    private static ReadOnlySpan<byte> HexDigits => "0123456789abcdef"u8;

    public static ReadOnlySpan<byte> HostName => "Host"u8;

    public static ReadOnlySpan<byte> JoinName => "Join"u8;

    public static ReadOnlySpan<byte> MatchName => "Match"u8;

    public static ReadOnlySpan<byte> PacketName => "Packet"u8;

    public static int WriteHost(
        long frame,
        ushort port,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, HostName, destination);
        return length + Strings.Format(destination[length..], " {0}\n"u8, 1, port, default, default, default, out _);
    }

    public static int WriteJoin(
        long frame,
        NetworkAddress host,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, JoinName, destination);
        return length + Strings.Format(destination[length..], " {0}\n"u8, 1, host, default, default, default, out _);
    }

    public static int WriteMatch(
        long frame,
        ReadOnlySpan<byte> bytes,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, MatchName, destination);
        length += WriteHex(bytes, destination[length..]);
        destination[length++] = (byte)'\n';
        return length;
    }

    public static int WritePacket(
        long frame,
        NetworkAddress from,
        ReadOnlySpan<byte> packet,
        Span<byte> destination)
    {
        var length = WriteFrame(frame, PacketName, destination);
        length += Strings.Format(destination[length..], " {0}"u8, 1, from, default, default, default, out _);
        length += WriteHex(packet, destination[length..]);
        destination[length++] = (byte)'\n';
        return length;
    }

    public static ReadOnlySpan<byte> SplitLine(
        ReadOnlySpan<byte> line,
        out long frame,
        out ReadOnlySpan<byte> name)
    {
        var rest = line.TrimEnd((byte)'\r').Trim((byte)' ');
        _ = Utf8.ReadInteger(InputWords.Take(ref rest), out frame);
        name = InputWords.Take(ref rest);
        return rest;
    }

    public static bool ReadHost(ReadOnlySpan<byte> text, out ushort port)
    {
        var isRead = Utf8.ReadInteger(text, out int number) == text.Length && number is >= 1 and <= ushort.MaxValue;
        port = isRead ? (ushort)number : (ushort)0;
        return isRead;
    }

    public static bool ReadJoin(ReadOnlySpan<byte> text, out NetworkAddress host)
    {
        return NetworkAddress.TryParse(text, 0, out host);
    }

    public static bool ReadMatch(ReadOnlySpan<byte> text, Span<byte> destination)
    {
        return ReadHex(text, destination, out var length) && length == destination.Length;
    }

    public static bool ReadPacket(
        ReadOnlySpan<byte> text,
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        packetBytes = 0;
        return NetworkAddress.TryParse(InputWords.Take(ref text), 0, out from) && ReadHex(text, destination, out packetBytes);
    }

    private static bool IsOfMatch(ReadOnlySpan<byte> name)
    {
        return name.SequenceEqual(PacketName) || name.SequenceEqual(MatchName) || name.SequenceEqual(HostName) || name.SequenceEqual(JoinName);
    }

    private static bool CheckMatchLine(ReadOnlySpan<byte> name, ReadOnlySpan<byte> text)
    {
        if (name.SequenceEqual(HostName))
        {
            return ReadHost(text, out _);
        }

        if (name.SequenceEqual(JoinName))
        {
            return ReadJoin(text, out _);
        }

        Span<byte> bytes = stackalloc byte[UdpSocket.MostPacketBytes];
        return name.SequenceEqual(MatchName)
            ? ReadMatch(text, bytes[..InputRecording.MatchBytes])
            : ReadPacket(text, bytes, out _, out _);
    }

    private static int WriteHex(ReadOnlySpan<byte> bytes, Span<byte> destination)
    {
        if (bytes.IsEmpty)
        {
            return 0;
        }

        destination[0] = (byte)' ';
        var length = 1;
        foreach (var value in bytes)
        {
            destination[length++] = HexDigits[value >> 4];
            destination[length++] = HexDigits[value & 15];
        }

        return length;
    }

    private static bool ReadHex(
        ReadOnlySpan<byte> text,
        Span<byte> destination,
        out int length)
    {
        length = 0;
        if (text.Length % 2 != 0 || text.Length / 2 > destination.Length)
        {
            return false;
        }

        for (var i = 0; i < text.Length; i += 2)
        {
            var high = ReadHexDigit(text[i]);
            var low = ReadHexDigit(text[i + 1]);
            if (high < 0 || low < 0)
            {
                return false;
            }

            destination[length++] = (byte)((high << 4) | low);
        }

        return true;
    }

    private static int ReadHexDigit(byte character)
    {
        return character switch
        {
            >= (byte)'0' and <= (byte)'9' => character - '0',
            >= (byte)'a' and <= (byte)'f' => character - 'a' + 10,
            _ => -1
        };
    }
}
