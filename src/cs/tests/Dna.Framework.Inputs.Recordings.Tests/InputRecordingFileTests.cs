// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputRecordingFileTests : IDisposable
{
    private const int HeaderBytes = InputRecordingFile.HeaderBytes;

    private static readonly string EveryLine = $"""
        1 Host 36210
        1 Join 10.0.0.1:4000
        1 Match {new string('7', 2 * InputRecording.MatchBytes)}
        1 Time 0.0166667
        1 Size 1280 720
        1 MouseMove 412.5 -300 3 -1E-07
        1 KeyDown W
        1 KeyRepeat W
        1 KeyUp Menu 7 8
        1 Packet 10.0.0.2:65535 00ff7f
        1 Packet 10.0.0.2:1
        1 State 5f1d3a0c9b2e7d48
        2 Time 0
        2 MouseMoveTo "#menu bar" > "Window" > [2]
        2 MouseButtonDown Left
        2 MouseButtonUp Forward
        2 MouseWheel 0 1.5
        900 Text 128578
        900 TextCommand Copy
        900 Size 0 0
        900 Time 3600.1234567
        900 State ffffffffffffffff

        """.ReplaceLineEndings("\n");

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dna-recordings-" + Guid.NewGuid().ToString("N"));

    public InputRecordingFileTests()
    {
        _ = Directory.CreateDirectory(_folder);
        LogMessages.Capture();
    }

    private string TextPath => Path.Combine(_folder, "input.txt");

    private string BinaryPath => Path.Combine(_folder, "input.recording");

    private string NewTextPath => Path.Combine(_folder, "new.txt");

    public void Dispose()
    {
        Assert.DoesNotContain(LogMessages.Messages, static message => message.Contains("never given back", StringComparison.Ordinal));
        LogMessages.Release();
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void WhenEachKindOfLineIsConvertedToBinaryAndBack_ThenItIsTheSame()
    {
        DotNetFile.WriteAllText(TextPath, EveryLine);

        Convert(TextPath, BinaryPath);
        Convert(BinaryPath, NewTextPath);

        Assert.True(InputRecordingFile.IsBinary(DotNetFile.ReadAllBytes(BinaryPath)));
        Assert.Equal(EveryLine, DotNetFile.ReadAllText(NewTextPath));
    }

    [Theory]
    [InlineData("128 Time 0\n")]
    [InlineData("1 Size 0 0\n")]
    [InlineData("1 Size 1280 720\n2 Size 1280 800\n")]
    [InlineData("1 MouseMove 5 6 5 6\n1 KeyDown W 0 0\n")]
    [InlineData("1 MouseMove 7 8 0 0\n2 MouseMoveTo \"A\"\n2 KeyDown W\n3 MouseButtonDown Left 7 8\n3 MouseButtonUp Left\n")]
    [InlineData("1 GamepadAdded 4\n1 GamepadButtonDown 1 South\n1 GamepadStickMove 4 Right 0.25 -0.5 5 6\n2 GamepadButtonUp 1 South\n2 GamepadRemoved 4\n3 KeyDown W\n")]
    public void WhenTextIsConvertedToBinaryAndBack_ThenItIsTheSame(string text)
    {
        DotNetFile.WriteAllText(TextPath, text);

        Convert(TextPath, BinaryPath);
        Convert(BinaryPath, NewTextPath);

        Assert.Equal(text, DotNetFile.ReadAllText(NewTextPath));
    }

    [Fact]
    public void WhenAWidgetsNamesAreAsLongAsTheyCanBe_ThenTheyAreConverted()
    {
        var text = $"1 MouseMoveTo \"{new string('a', InputRecording.MostNamesBytes - 2)}\"\n";
        DotNetFile.WriteAllText(TextPath, text);

        Convert(TextPath, BinaryPath);
        Convert(BinaryPath, NewTextPath);

        Assert.Equal(text, DotNetFile.ReadAllText(NewTextPath));
    }

    [Fact]
    public void WhenOnlyTheFoldersNameEndsWithTxt_ThenTheRecordingIsBinary()
    {
        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(_folder, "a.txt")).FullName, "input.recording");
        DotNetFile.WriteAllText(TextPath, EveryLine);

        Convert(TextPath, path);

        Assert.True(InputRecordingFile.IsBinary(DotNetFile.ReadAllBytes(path)));
    }

    [Fact]
    public void WhenTheNewFileCannotBeMade_ThenNoMemoryIsKept()
    {
        DotNetFile.WriteAllText(TextPath, EveryLine);
        _ = Memory.LocalStack;
        var liveCount = Memory.Allocator.LiveCount;

        var converted = InputRecordings.Convert(
            Encoding.UTF8.GetBytes(TextPath),
            Encoding.UTF8.GetBytes(Path.Combine(_folder, "missing", "input.recording")));

        Assert.True(converted.IsError);
        Assert.Equal(liveCount, Memory.Allocator.LiveCount);
    }

    [Fact]
    public void GivenAFileThatEndsInItsHeader_WhenItIsRead_ThenItIsAnError()
    {
        DotNetFile.WriteAllBytes(BinaryPath, "DNAINPUT"u8);

        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(BinaryPath), Encoding.UTF8.GetBytes(NewTextPath));

        Assert.Equal(ErrorCode.WrongVersion, converted.Error.Code);
    }

    [Fact]
    public void GivenABlockWithMoreBytesThanItSays_WhenItIsRead_ThenItIsAnError()
    {
        var file = new byte[HeaderBytes + 11];
        InputRecordingFile.WriteHeader(file);
        file[HeaderBytes + 1] = 1;
        file[HeaderBytes + 5] = 2;
        DotNetFile.WriteAllBytes(BinaryPath, file);

        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(BinaryPath), Encoding.UTF8.GetBytes(NewTextPath));

        Assert.Equal(ErrorCode.FileDamaged, converted.Error.Code);
    }

    [Fact]
    public void WhenANumberNeverEnds_ThenTheEntriesAreDamaged()
    {
        var entries = new byte[11];
        entries.AsSpan().Fill(255);
        entries[0] = (byte)InputRecordingEntry.Time;

        Assert.False(IsRead(entries));
    }

    [Fact]
    public void WhenAPacketIsTooLong_ThenTheEntriesAreDamaged()
    {
        var entries = new byte[UdpSocket.MostPacketBytes + 64];
        var writer = new InputRecordingWriter(entries, InputRecordingEntry.Packet);
        writer.Write(1u);
        writer.Write((ushort)1);
        writer.WriteNumber(UdpSocket.MostPacketBytes + 1);
        writer.Write(new byte[UdpSocket.MostPacketBytes + 1]);

        Assert.False(IsRead(entries.AsSpan(0, writer.Length)));
    }

    [Fact]
    public void WhenARecordingOfManyBlocksIsConvertedToBinaryAndBack_ThenItIsTheSameAndMuchSmaller()
    {
        var text = CreateLongText(20_000);
        DotNetFile.WriteAllText(TextPath, text);

        Convert(TextPath, BinaryPath);
        Convert(BinaryPath, NewTextPath);

        Assert.Equal(text, DotNetFile.ReadAllText(NewTextPath));
        Assert.InRange(DotNetFile.ReadAllBytes(BinaryPath).Length, 1, text.Length / 4);
    }

    [Fact]
    public void WhenPacketsFillABlock_ThenEachIsKept()
    {
        var packet = new System.Text.StringBuilder();
        for (var i = 0; i < UdpSocket.MostPacketBytes; i++)
        {
            _ = packet.Append(((i * i * 7) % 256).ToString("x2", null));
        }

        var text = new System.Text.StringBuilder();
        for (var port = 1; port <= 200; port++)
        {
            _ = text.Append("1 Packet 10.0.0.1:").Append(port).Append(' ').Append(packet).Append('\n');
        }

        DotNetFile.WriteAllText(TextPath, text.ToString());

        Convert(TextPath, BinaryPath);
        Convert(BinaryPath, NewTextPath);

        Assert.Equal(text.ToString(), DotNetFile.ReadAllText(NewTextPath));
    }

    [Fact]
    public void WhenBlocksCannotBeMadeSmaller_ThenEachEntryIsKept()
    {
        var text = new System.Text.StringBuilder();
        var hash = 1ul;
        for (var i = 0; i < 20_000; i++)
        {
            hash = (hash * 6364136223846793005) + 1442695040888963407;
            _ = text.Append("1 State ").Append((hash ^ (hash >> 32)).ToString("x16", null)).Append('\n');
        }

        DotNetFile.WriteAllText(TextPath, text.ToString());

        Convert(TextPath, BinaryPath);
        Convert(BinaryPath, NewTextPath);

        Assert.Equal(text.ToString(), DotNetFile.ReadAllText(NewTextPath));
    }

    [Fact]
    public void GivenARecordingThatWasCut_WhenItIsRead_ThenItHasTheBlocksBeforeAndAWarning()
    {
        var longText = CreateLongText(6000);
        DotNetFile.WriteAllText(TextPath, longText);
        Convert(TextPath, BinaryPath);
        var bytes = DotNetFile.ReadAllBytes(BinaryPath);
        DotNetFile.WriteAllBytes(BinaryPath, bytes[..^3]);

        Convert(BinaryPath, NewTextPath);

        var text = DotNetFile.ReadAllText(NewTextPath);
        Assert.NotEqual(string.Empty, text);
        Assert.StartsWith(text, longText, StringComparison.Ordinal);
        Assert.Contains("ends in the middle", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(8, 2, ErrorCode.WrongVersion)]
    [InlineData(HeaderBytes, 9, ErrorCode.FileDamaged)]
    [InlineData(HeaderBytes + 3, 200, ErrorCode.FileDamaged)]
    [InlineData(HeaderBytes + 7, 200, ErrorCode.FileDamaged)]
    [InlineData(HeaderBytes + 8, 255, ErrorCode.FileDamaged)]
    public void GivenADamagedRecording_WhenItIsRead_ThenItIsAnError(
        int index,
        byte value,
        ErrorCode error)
    {
        DotNetFile.WriteAllText(TextPath, EveryLine);
        Convert(TextPath, BinaryPath);
        var bytes = DotNetFile.ReadAllBytes(BinaryPath);
        bytes[index] = value;
        DotNetFile.WriteAllBytes(BinaryPath, bytes);

        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(BinaryPath), Encoding.UTF8.GetBytes(NewTextPath));

        Assert.True(converted.IsError);
        Assert.Equal(error, converted.Error.Code);
        Assert.False(DotNetFile.Exists(NewTextPath));
    }

    [Fact]
    public void GivenAWholeBlockWithADamagedEntry_WhenItIsConverted_ThenItIsAnError()
    {
        byte[] entries = [(byte)InputRecordingEntry.NextFrame, (byte)InputRecordingEntry.Time, 0, 255];
        var file = new byte[HeaderBytes + InputRecordingFile.BlockHeaderBytes + entries.Length];
        InputRecordingFile.WriteHeader(file);
        _ = InputRecordingFile.WriteBlock(entries, file.AsSpan(HeaderBytes), entries.Length);
        DotNetFile.WriteAllBytes(BinaryPath, file);

        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(BinaryPath), Encoding.UTF8.GetBytes(NewTextPath));

        Assert.Equal(ErrorCode.FileDamaged, converted.Error.Code);
        Assert.False(DotNetFile.Exists(NewTextPath));
    }

    [Fact]
    public void WhenEntriesAreDamaged_ThenTheyAreReadWithoutACrash()
    {
        var entries = new byte[40];
        var number = 1u;
        for (var i = 0; i < 20_000; i++)
        {
            for (var j = 0; j < entries.Length; j++)
            {
                number = (number * 1664525) + 1013904223;
                entries[j] = (byte)((number >> 24) % (j % 2 == 0 ? 13 : 256));
            }

            _ = IsRead(entries);
        }
    }

    [Fact]
    public void WhenARecordingIsFlushed_ThenTheFileAlreadyHasItsFrames()
    {
        Assert.False(InputRecording.Create(Encoding.UTF8.GetBytes(BinaryPath), out var recording).IsError);
        for (var frame = 1; frame <= 3; frame++)
        {
            Assert.True(recording.BeginFrame(frame, TimeSpan.FromSeconds(0.6)));
            recording.Flush();
        }

        DotNetFile.Copy(BinaryPath, Path.Combine(_folder, "crashed.recording"));
        Assert.True(recording.Destroy());

        Convert(Path.Combine(_folder, "crashed.recording"), NewTextPath);
        Assert.Equal("1 Time 0.6\n2 Time 0.6\n3 Time 0.6\n", DotNetFile.ReadAllText(NewTextPath));
    }

    [Fact]
    public void WhenEachFlushHasTheSamePacket_ThenOnlyTheFirstTakesItsWholeSize()
    {
        const int PacketCount = 100;
        var packet = new byte[256];
        for (var i = 0; i < packet.Length; i++)
        {
            packet[i] = (byte)i;
        }

        Assert.True(NetworkAddress.TryParse("10.0.0.1:1"u8, 0, out var from));
        Assert.False(InputRecording.Create(Encoding.UTF8.GetBytes(BinaryPath), out var recording).IsError);
        for (var i = 0; i < PacketCount; i++)
        {
            recording.WritePacket(from, packet);
            recording.Flush();
        }

        Assert.True(recording.Destroy());

        Convert(BinaryPath, NewTextPath);
        var line = $"1 Packet 10.0.0.1:1 {System.Convert.ToHexStringLower(packet)}\n";
        var expected = new System.Text.StringBuilder();
        for (var i = 0; i < PacketCount; i++)
        {
            _ = expected.Append(line);
        }

        Assert.Equal(expected.ToString(), DotNetFile.ReadAllText(NewTextPath));
        Assert.InRange(DotNetFile.ReadAllBytes(BinaryPath).Length, 1, PacketCount * packet.Length / 4);
    }

    [Fact]
    public void GivenARecordingAsText_WhenItsTextIsLongerThanABlock_ThenAllOfItIsWrittenInOrder()
    {
        Assert.False(InputRecording.Create(Encoding.UTF8.GetBytes(NewTextPath), out var recording).IsError);
        var expected = new System.Text.StringBuilder();
        for (var frame = 1; frame <= 10_000; frame++)
        {
            recording.SetFrame(frame);
            recording.WriteTime(TimeSpan.Zero);
            _ = expected.Append(frame).Append(" Time 0\n");
        }

        Assert.True(recording.Destroy());

        Assert.InRange(expected.Length, InputRecordingFile.MostBlockBytes + 1, int.MaxValue);
        Assert.Equal(expected.ToString(), DotNetFile.ReadAllText(NewTextPath));
    }

    [Fact]
    public void WhenAWidgetsEntryIsLongerThanItCanBe_ThenTheEntriesAreDamaged()
    {
        var entries = new byte[InputRecording.MostNamesBytes + 64];
        var writer = new InputRecordingWriter(entries, InputRecordingEntry.Widget);
        writer.WriteNumber(InputRecording.MostNamesBytes + 1);
        writer.Write(new byte[InputRecording.MostNamesBytes + 1]);

        Assert.False(IsRead(entries.AsSpan(0, writer.Length)));
    }

    [Fact]
    public void WhenAWidgetsNamesAreTooLong_ThenConvertingIsAnError()
    {
        DotNetFile.WriteAllText(TextPath, $"1 MouseMoveTo \"{new string('a', InputRecording.MostNamesBytes)}\"\n");

        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(TextPath), Encoding.UTF8.GetBytes(BinaryPath));

        Assert.Equal(ErrorCode.OutOfRange, converted.Error.Code);
        Assert.False(DotNetFile.Exists(BinaryPath));
    }

    [Fact]
    public void WhenTheNewFileIsThereAlready_ThenItIsKeptAndConvertingIsAnError()
    {
        DotNetFile.WriteAllText(TextPath, EveryLine);
        var path = Encoding.UTF8.GetBytes(TextPath);

        var converted = InputRecordings.Convert(path, path);

        Assert.Equal(ErrorCode.FileUnwritable, converted.Error.Code);
        Assert.Equal(EveryLine, DotNetFile.ReadAllText(TextPath));
    }

    private static bool IsRead(ReadOnlySpan<byte> entries)
    {
        Span<byte> line = stackalloc byte[InputRecordingText.MostLineBytes];
        var writer = default(InputRecordingText);
        var reader = new BytesReader(entries);
        var isRead = true;
        while (isRead && !reader.Rest.IsEmpty)
        {
            isRead = writer.TryWriteNext(ref reader, line, out _);
        }

        return isRead;
    }

    private static void Convert(string path, string newPath)
    {
        var converted = InputRecordings.Convert(Encoding.UTF8.GetBytes(path), Encoding.UTF8.GetBytes(newPath));
        Assert.False(converted.IsError);
    }

    private static string CreateLongText(int frameCount)
    {
        var text = new System.Text.StringBuilder();
        for (var frame = 1; frame <= frameCount; frame++)
        {
            var hash = (ulong)(frame / 13) * 0x9E3779B97F4A7C15;
            _ = text.Append(frame).Append(" Time 0.0").Append(1001 + (frame % 9)).Append('\n');
            _ = text.Append(frame).Append(" State ").Append(hash.ToString("x16", null)).Append('\n');
        }

        return text.ToString();
    }
}
