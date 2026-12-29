// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[AllowCopy]
internal struct MultiplayerSocket
{
    private const uint FirstMadeUpIp = 0x0A000001;
    private const int MostIps = 64;

    private UdpSocket _socket;
    private ArrayBounded<uint> _ips;
    private bool _isFullLogged;

    public ushort Port { get; private set; }

    public static Result Create(ushort port, out MultiplayerSocket socket)
    {
        socket = default;
        socket.Port = port;
        if (!Game.MatchReplay.IsAlive)
        {
            var created = UdpSocket.Create(port);
            if (!created.TryGetValue(out socket._socket))
            {
                return created.Error;
            }

            socket.Port = socket._socket.Port;
        }

        if (Game.MatchReplay.IsAlive || Game.Recording.IsAlive)
        {
            socket._ips = ArrayBounded.Create<uint>(Memory.Allocator, MostIps);
        }

        return Result.Success;
    }

    public static NetworkAddress GetMadeUpAddress(NetworkAddress first)
    {
        return new NetworkAddress(FirstMadeUpIp, first.Port);
    }

    public NetworkAddress HideIp(NetworkAddress address)
    {
        if (!_ips.IsAlive)
        {
            return address;
        }

        var index = _ips.AsSpan().IndexOf(address.Ip);
        if (index < 0)
        {
            if (_ips.Count == MostIps)
            {
                LogFull();
                return default;
            }

            index = _ips.Count;
            _ = _ips.Add(address.Ip);
        }

        return new NetworkAddress(FirstMadeUpIp + (uint)index, address.Port);
    }

    public bool TryReceive(
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        var isReceived = _socket.IsAlive
            ? TryReceiveFromSocket(destination, out from, out packetBytes)
            : Game.MatchReplay.TryReadPacket(destination, out from, out packetBytes);
        if (isReceived && _ips.IsAlive && Game.Recording.IsAlive)
        {
            Game.KeepRecording(Game.Recording.WritePacket(from, destination[..packetBytes]));
        }

        return isReceived;
    }

    public readonly void Send(NetworkAddress to, ReadOnlySpan<byte> packet)
    {
        if (!_socket.IsAlive)
        {
            return;
        }

        var address = _ips.IsAlive ? new NetworkAddress(_ips[(int)(to.Ip - FirstMadeUpIp)], to.Port) : to;
        _ = _socket.Send(address, packet);
    }

    public void Destroy()
    {
        _socket.Destroy();
        _ips.Destroy();
        this = default;
    }

    private bool TryReceiveFromSocket(
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        while (_socket.TryReceive(destination, out var sender, out packetBytes))
        {
            var isOfMatch = new BytesReader(destination[..packetBytes]).Read<uint>() == MultiplayerPacket.Format;
            from = isOfMatch ? HideIp(sender) : default;
            if (!from.IsNone)
            {
                return true;
            }
        }

        from = default;
        return false;
    }

    private void LogFull()
    {
        if (!_isFullLogged)
        {
            _isFullLogged = true;
            Log.Warning("Packets from new players are ignored, because a recorded match has at most {0} IP addresses."u8, MostIps);
        }
    }
}
