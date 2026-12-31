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
    private MultiplayerDelayedPackets _delayed;
    private bool _isFullLogged;

    public ushort Port { get; private set; }

    public TimeSpan Now { get; set; }

    public static Result Create(ushort port, out MultiplayerSocket socket)
    {
        socket = default;
        socket.Port = port;
        if (!Multiplayer.MatchReplay.IsAlive)
        {
            var created = UdpSocket.Create(port);
            if (!created.TryGetValue(out socket._socket))
            {
                return created.Error;
            }

            socket.Port = socket._socket.Port;
            if (Multiplayer.NetworkDelay > TimeSpan.Zero)
            {
                socket._delayed = MultiplayerDelayedPackets.Create(Multiplayer.NetworkDelay);
                Log.Info("Packets are received {0} ms late, because of --network-delay."u8, (int)Multiplayer.NetworkDelay.TotalMilliseconds);
            }
        }

        if (Multiplayer.MatchReplay.IsAlive || Multiplayer.Recording.IsAlive)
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
            ? TryReceiveOnTime(destination, out from, out packetBytes)
            : Multiplayer.MatchReplay.TryReadPacket(destination, out from, out packetBytes);
        if (isReceived && _ips.IsAlive && Multiplayer.Recording.IsAlive)
        {
            Multiplayer.Recording.WritePacket(from, destination[..packetBytes]);
            Multiplayer.Recording.Flush();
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
        _delayed.Destroy();
        this = default;
    }

    private bool TryReceiveOnTime(
        Span<byte> destination,
        out NetworkAddress from,
        out int packetBytes)
    {
        if (!_delayed.IsAlive)
        {
            return TryReceiveFromSocket(destination, out from, out packetBytes);
        }

        while (!_delayed.IsFull && TryReceiveFromSocket(destination, out from, out packetBytes))
        {
            _delayed.Add(Now, from, destination[..packetBytes]);
        }

        return _delayed.TryTake(
            Now,
            destination,
            out from,
            out packetBytes);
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
