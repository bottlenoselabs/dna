// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class MultiplayerRecordingTests : IDisposable
{
    private const double MostSecondsToArrive = 10;
    private const int StepsToPlay = 10;

    private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1.0 / 60);

    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-match-" + Guid.NewGuid().ToString("N") + ".txt");
    private readonly World _hostWorld;
    private readonly World _guestWorld;
    private readonly ArrayDynamic<byte> _bytes;
    private InputReplay _replay;
    private MultiplayerSession _host;
    private MultiplayerSession _guest;
    private int _frameCount;

    public MultiplayerRecordingTests()
    {
        LogMessages.Capture();
        Assert.False(Jobs.Initialize(1).IsError);
        _hostWorld = World.Create("Host"u8);
        _guestWorld = World.Create("Guest"u8);
        _bytes = ArrayDynamic.Create<byte>(Memory.Allocator);
    }

    public void Dispose()
    {
        _host.Destroy();
        _guest.Destroy();
        _ = Game.Recording.Destroy();
        Game.MatchReplay = default;
        _ = Game.ChooseMatch(default);
        _replay.Destroy();
        _bytes.Destroy();
        _guestWorld.Destroy();
        _hostWorld.Destroy();
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        Jobs.Shutdown();
        LogMessages.Release();
        System.IO.File.Delete(_path);
    }

    [Fact]
    public void GivenARecordedHost_WhenItIsReplayedAlone_ThenItsGuestPlaysTheSameSteps()
    {
        var recorded = RecordHost();

        var replayed = ReplayHost("1.0"u8);

        Assert.Contains(recorded, static step => step.EndsWith("guest 7", StringComparison.Ordinal));
        Assert.Equal(recorded, replayed);
    }

    [Fact]
    public void GivenARecordedGuest_WhenItIsReplayedAlone_ThenItPlaysTheSameSteps()
    {
        var options = CreateOptions("1.0"u8);
        _host = MultiplayerSession.CreateHost(options, 0).Value;
        var hostAddress = GetAddress(_host.Port);
        BeginRecording();
        _guest = MultiplayerSession.CreateGuest(options, hostAddress).Value;
        var recorded = PlayTogether(_guest, _guestWorld, _host, _hostWorld);
        BeginReplay();

        _guest = MultiplayerSession.CreateGuest(options, hostAddress).Value;
        var replayed = Replay(_guest, _guestWorld);

        Assert.Contains(recorded, static step => step.EndsWith("guest 7", StringComparison.Ordinal));
        Assert.Equal(recorded, replayed);
    }

    [Fact]
    public void GivenARecordedHost_WhenANewerVersionReplaysIt_ThenTheGuestStillJoins()
    {
        var recorded = RecordHost();

        var replayed = ReplayHost("2.0"u8);

        Assert.Equal(recorded, replayed);
    }

    [Fact]
    public void WhenAHostIsRecorded_ThenTheRecordingHasNoRealAddress()
    {
        _ = RecordHost();

        var text = System.IO.File.ReadAllText(_path);
        Assert.Contains(" Packet 10.0.0.1:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", text, StringComparison.Ordinal);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("joined from 10.0.0.1:", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenAGuestIsRecorded_ThenNeitherTheRecordingNorTheLogHasTheHostsRealAddress()
    {
        BeginRecording();
        Assert.False(Game.ChooseMatch(new GameCommandLine { HostToJoin = GetAddress(4000) }).IsError);

        _guest = MultiplayerSession.CreateGuest(CreateOptions("1.0"u8), Game.HostToJoin).Value;
        Assert.True(Game.Recording.Destroy());

        var text = System.IO.File.ReadAllText(_path);
        Assert.Contains("1 Join 10.0.0.1:4000\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", text, StringComparison.Ordinal);
        Assert.Contains(LogMessages.Messages, static message => message.Contains("10.0.0.1:4000", StringComparison.Ordinal));
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("127.0.0.1", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenAGameHostsWhileItIsRecorded_ThenTheRecordingSaysSo()
    {
        var commandLine = new GameCommandLine
        {
            IsHosting = true,
            HostPort = 4000
        };
        BeginRecording();

        Assert.False(Game.ChooseMatch(commandLine).IsError);
        Assert.True(Game.Recording.Destroy());

        Assert.Equal("1 Host 4000\n", System.IO.File.ReadAllText(_path));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 4000)]
    public void GivenAReplay_WhenTheCommandLineAlsoHostsOrJoins_ThenItIsAnError(bool isHosting, ushort portToJoin)
    {
        System.IO.File.WriteAllText(_path, "1 Host 4000\n");
        BeginReplay();
        var commandLine = new GameCommandLine
        {
            IsHosting = isHosting,
            HostToJoin = portToJoin == 0 ? default : GetAddress(portToJoin)
        };

        var chosen = Game.ChooseMatch(commandLine);

        Assert.True(chosen.IsError);
    }

    [Fact]
    public void WhenAFrameHasMorePacketsThanTheBufferHolds_ThenEachIsRecorded()
    {
        const int packetCount = 300;
        var packet = new byte[UdpSocket.MostPacketBytes];
        packet.AsSpan().Fill(0xA7);
        BeginRecording();
        Assert.True(Game.Recording.BeginFrame(1, FrameTime));

        for (var i = 0; i < packetCount; i++)
        {
            Assert.True(Game.Recording.WritePacket(GetAddress(4000), packet));
        }

        BeginReplay();
        var received = new byte[UdpSocket.MostPacketBytes];
        var receivedCount = 0;
        while (Game.MatchReplay.TryReadPacket(received, out _, out var packetBytes))
        {
            Assert.Equal(packet, received[..packetBytes]);
            receivedCount++;
        }

        Assert.Equal(packetCount, receivedCount);
    }

    [Fact]
    public void GivenTwoMatchesInOneFrame_WhenTheyAreReplayed_ThenEachGetsItsOwnPackets()
    {
        var match = new string('0', 2 * MultiplayerRecording.MatchBytes);
        System.IO.File.WriteAllText(_path, $"1 Match {match}\n1 Packet 10.0.0.1:1 01\n1 Match {match}\n1 Packet 10.0.0.1:1 02\n");
        BeginReplay();
        var bytes = new byte[UdpSocket.MostPacketBytes];

        Assert.True(Game.MatchReplay.TryReadMatch(bytes.AsSpan(0, MultiplayerRecording.MatchBytes)));
        Assert.True(Game.MatchReplay.TryReadPacket(bytes, out _, out _));
        Assert.Equal(1, bytes[0]);
        Assert.False(Game.MatchReplay.TryReadPacket(bytes, out _, out _));
        Assert.True(Game.MatchReplay.TryReadMatch(bytes.AsSpan(0, MultiplayerRecording.MatchBytes)));
        Assert.True(Game.MatchReplay.TryReadPacket(bytes, out _, out _));
        Assert.Equal(2, bytes[0]);
    }

    [Fact]
    public void WhenARecordedMatchHasTooManyIps_ThenNewOnesAreNoneAndTheFirstIsKept()
    {
        const int mostIps = 64;
        BeginRecording();
        Assert.False(MultiplayerSocket.Create(0, out var socket).IsError);

        for (var i = 1; i <= mostIps; i++)
        {
            Assert.False(socket.HideIp(GetAddress($"10.0.1.{i}:4000")).IsNone);
        }

        var tooMany = socket.HideIp(GetAddress("10.0.2.1:4000"));
        _ = socket.HideIp(GetAddress("10.0.2.2:4000"));
        var first = socket.HideIp(GetAddress("10.0.1.1:5000"));
        socket.Destroy();

        Assert.True(tooMany.IsNone);
        Assert.Equal(GetAddress("10.0.0.1:5000"), first);
        _ = Assert.Single(LogMessages.Messages, static message => message.Contains("at most 64 IP addresses", StringComparison.Ordinal));
    }

    [Fact]
    public void WhenARecordedHostGetsPacketsThatAreNotDnas_ThenTheyAreNotRecorded()
    {
        BeginRecording();
        Assert.False(MultiplayerSocket.Create(0, out var socket).IsError);
        var sender = UdpSocket.Create(0).Value;
        byte[] ofMatch = [0x44, 0x4E, 0x41, 0x31, 5];
        Assert.False(sender.Send(GetAddress(socket.Port), [1, 2, 3, 4, 5]).IsError);
        Assert.False(sender.Send(GetAddress(socket.Port), ofMatch).IsError);

        var received = new byte[UdpSocket.MostPacketBytes];
        var packetBytes = 0;
        var start = Stopwatch.GetTimestamp();
        while (packetBytes == 0 && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _ = socket.TryReceive(received, out _, out packetBytes);
        }

        socket.Destroy();
        sender.Destroy();
        Assert.True(Game.Recording.Destroy());
        Assert.Equal(ofMatch, received[..packetBytes]);
        Assert.EndsWith(" 444e413105\n", Assert.Single(System.IO.File.ReadAllLines(_path)) + "\n", StringComparison.Ordinal);
    }

    [Fact]
    public void GivenARecordingWithoutAMatch_WhenAHostReplaysIt_ThenItIsAnError()
    {
        System.IO.File.WriteAllText(_path, "1 Time 0.01\n");
        BeginReplay();

        var created = MultiplayerSession.CreateHost(CreateOptions("1.0"u8), 0);

        Assert.True(created.IsError);
    }

    private static MultiplayerOptions CreateOptions(ReadOnlySpan<byte> version)
    {
        return new MultiplayerOptions
        {
            Version = version,
            PlayerCount = 2,
            InputBytes = 1,
            StepsPerSecond = 60
        };
    }

    private static NetworkAddress GetAddress(ushort port)
    {
        return GetAddress($"127.0.0.1:{port}");
    }

    private static NetworkAddress GetAddress(string text)
    {
        Assert.True(NetworkAddress.TryParse(Encoding.UTF8.GetBytes(text), 0, out var address));
        return address;
    }

    private void BeginRecording()
    {
        Assert.False(InputRecording.Create(Encoding.UTF8.GetBytes(_path), out Game.Recording).IsError);
    }

    private void BeginReplay()
    {
        _host.Destroy();
        _guest.Destroy();
        Assert.True(Game.Recording.Destroy());
        Assert.False(InputReplay.Create(Encoding.UTF8.GetBytes(_path), out _replay).IsError);
        Game.MatchReplay = MultiplayerReplay.Create(_replay.Text);
    }

    private List<string> RecordHost()
    {
        var options = CreateOptions("1.0"u8);
        BeginRecording();
        _host = MultiplayerSession.CreateHost(options, 0).Value;
        var recording = Game.Recording;
        Game.Recording = default;
        _guest = MultiplayerSession.CreateGuest(options, GetAddress(_host.Port)).Value;
        Game.Recording = recording;
        var steps = PlayTogether(_host, _hostWorld, _guest, _guestWorld);
        _host.Destroy();
        _guest.Destroy();
        Assert.True(Game.Recording.Destroy());
        return steps;
    }

    private List<string> ReplayHost(ReadOnlySpan<byte> version)
    {
        BeginReplay();
        _host = MultiplayerSession.CreateHost(CreateOptions(version), 0).Value;
        return Replay(_host, _hostWorld);
    }

    private List<string> PlayTogether(
        MultiplayerSession recorded,
        World recordedWorld,
        MultiplayerSession other,
        World otherWorld)
    {
        var steps = new List<string>();
        var otherSteps = new List<string>();
        var clock = new GameClock(60);
        var otherClock = new GameClock(60);
        var bothPlayedCount = 0;
        var start = Stopwatch.GetTimestamp();
        while (bothPlayedCount < StepsToPlay && Stopwatch.GetElapsedTime(start).TotalSeconds < MostSecondsToArrive)
        {
            _frameCount++;
            Assert.True(Game.Recording.BeginFrame(_frameCount, FrameTime));
            Play(recorded, ref clock, recordedWorld, steps);
            Play(other, ref otherClock, otherWorld, otherSteps);
            bothPlayedCount = steps.Count(static step => step.EndsWith("guest 7", StringComparison.Ordinal));
        }

        return steps;
    }

    private List<string> Replay(MultiplayerSession session, World world)
    {
        var steps = new List<string>();
        var clock = new GameClock(60);
        for (var frame = 1; frame <= _frameCount; frame++)
        {
            Game.MatchReplay.BeginFrame(frame);
            Play(session, ref clock, world, steps);
        }

        return steps;
    }

    private void Play(
        MultiplayerSession session,
        ref GameClock clock,
        World world,
        List<string> steps)
    {
        session.Receive(FrameTime, ref clock);
        if (session.TryTakeWorld(out var bytes))
        {
            Assert.False(world.Read(bytes).IsError);
        }

        if (session.IsWorldWanted(world))
        {
            _bytes.Clear();
            world.Write(_bytes);
            session.SendWorld(world, _bytes.AsSpan());
        }

        clock.Advance(FrameTime);
        while (session.TryStep(ref clock))
        {
            session.PlayStep([(byte)(session.Role == MultiplayerRole.Host ? 5 : 7)], out var step);
            steps.Add($"{clock.StepCount}: {(step.IsPlaying(1) ? "guest" : "alone")} {step.GetInput(1)[0]}");
        }

        session.Send();
    }
}
