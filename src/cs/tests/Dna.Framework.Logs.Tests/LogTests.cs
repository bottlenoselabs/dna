// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class LogTests : IDisposable
{
    private const int RepeatCount = 1000;

    private int _readCount;

    public LogTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        Log.MinimumLevel = LogLevel.Debug;
        LogMessages.Release();
    }

    [Fact]
    public void WhenAMessageIsLoggedWithValues_ThenItHasThem()
    {
        StringInline name = "Ada"u8;

        Log.Info("{0} joined, {1} of {2:X}"u8, name, 3, 255);

        Assert.Equal("Ada joined, 3 of FF", Assert.Single(LogMessages.Messages));
    }

    [Fact]
    public void WhenAMessageIsLoggedWithoutValues_ThenItIsWrittenAsItIs()
    {
        Log.Warning("{0} isn't a value"u8);

        Assert.Equal("{0} isn't a value", Assert.Single(LogMessages.Messages));
    }

    [Fact]
    public void GivenALevelThatIsLeftOut_WhenAMessageIsLogged_ThenItsValuesAreNotRead()
    {
        Log.Debug("{0}"u8, Read());

        Assert.Empty(LogMessages.Messages);
        Assert.Equal(0, _readCount);
    }

    [Fact]
    public void GivenALevelThatIsNotLeftOut_WhenAMessageIsLogged_ThenItsValuesAreRead()
    {
        Log.Info("{0}"u8, Read());

        Assert.Equal("1", Assert.Single(LogMessages.Messages));
    }

    [Fact]
    public void GivenAMinimumLevel_WhenMessagesAreLogged_ThenThoseBelowItAreNotWritten()
    {
        Log.MinimumLevel = LogLevel.Error;

        Log.Info("info"u8);
        Log.Warning("warning {0}"u8, 1);
        Log.Error("error {0}"u8, 2);

        Assert.Equal("error 2", Assert.Single(LogMessages.Messages));
    }

    [Fact]
    public void GivenNoLevelToWrite_WhenAnErrorIsLogged_ThenItIsNotWritten()
    {
        Log.MinimumLevel = LogLevel.None;

        Log.Error("error"u8);

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenNoLevelToWrite_WhenACheckFails_ThenItIsStillWritten()
    {
        Log.MinimumLevel = LogLevel.None;

        Checks.Fail("check {0}"u8, 1);

        Assert.Equal("check 1", Assert.Single(LogMessages.Messages));
    }

    [Fact]
    public void WhenACheckFailsWithValues_ThenTheyAreWrittenAsInTheLog()
    {
        Checks.Fail("{0}"u8, 'x');
        Checks.Fail("{0} {1:x}"u8, 'x', -1);
        Checks.Fail("{0} {1:x} {2:x}"u8, 'x', -1, (short)-1);

        Assert.Equal(["x", "x ffffffff", "x ffffffff ffff"], LogMessages.Messages);
    }

    [Fact]
    public void WhenAMessageIsTooLong_ThenItEndsWithAnEllipsis()
    {
        Log.Info(Encoding.UTF8.GetBytes("{0} " + new string('é', Log.MaximumMessageBytes)), 1);

        var message = Assert.Single(LogMessages.Messages);
        Assert.EndsWith("é…", message, StringComparison.Ordinal);
        Assert.DoesNotContain("\uFFFD", message, StringComparison.Ordinal);
        Assert.InRange(Encoding.UTF8.GetByteCount(message), Log.MaximumMessageBytes - 4, Log.MaximumMessageBytes);
    }

    [Fact]
    public void WhenACheckFailsWithATooLongMessage_ThenItEndsWithAnEllipsis()
    {
        Checks.Fail(Encoding.UTF8.GetBytes("{0} " + new string('é', Process.MaximumCrashMessageBytes)), 1);

        var message = Assert.Single(LogMessages.Messages);
        Assert.EndsWith("é…", message, StringComparison.Ordinal);
        Assert.InRange(Encoding.UTF8.GetByteCount(message), Process.MaximumCrashMessageBytes - 4, Process.MaximumCrashMessageBytes);
    }

    [Theory]
    [InlineData(LogLevel.Debug, "dbug")]
    [InlineData(LogLevel.Info, "info")]
    [InlineData(LogLevel.Warning, "warn")]
    [InlineData(LogLevel.Error, "fail")]
    public void WhenALineIsWritten_ThenItHasTheTimeAndTheLevel(LogLevel level, string name)
    {
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];

        var length = LogLine.Write(line, level, new DateTime(2026, 12, 13, 9, 5, 7, 42), "Low memory"u8, default);

        Assert.Equal($"09:05:07.042 {name}: Low memory\n", Encoding.UTF8.GetString(line[..length]));
    }

    [Fact]
    public void WhenTheLongestMessageIsWritten_ThenItFitsInALine()
    {
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var message = new byte[Log.MaximumMessageBytes];
        message.AsSpan().Fill((byte)'a');

        var length = LogLine.Write(line, LogLevel.Warning, default, message, default);

        Assert.Equal((byte)'\n', line[length - 1]);
    }

    [Fact]
    public void GivenAKnownCallSite_WhenALineIsWritten_ThenItIsBeforeTheMessage()
    {
        TestMemory.InitializeShared();
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var id = 0L;
        var callSite = MemoryCallSite.Get(ref id, "Systems/Storm.cs"u8, 41);

        var length = LogLine.Write(line, LogLevel.Error, new DateTime(2026, 12, 13, 9, 5, 7, 42), "Low memory"u8, callSite);

        Assert.Equal("09:05:07.042 fail (Systems/Storm.cs:41): Low memory\n", Encoding.UTF8.GetString(line[..length]));
    }

    [Fact]
    public void GivenTheLongestCallSite_WhenTheLongestMessageIsWritten_ThenItFitsInALine()
    {
        TestMemory.InitializeShared();
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var message = new byte[Log.MaximumMessageBytes];
        message.AsSpan().Fill((byte)'a');
        var file = new byte[1024];
        file.AsSpan().Fill((byte)'b');
        var id = 0L;
        var callSite = MemoryCallSite.Get(ref id, file, int.MaxValue);

        var length = LogLine.Write(line, LogLevel.Warning, default, message, callSite);

        Assert.True(callSite.IsKnown);
        Assert.Equal((byte)'\n', line[length - 1]);
    }

    [Theory]
    [InlineData("a\n", "a\n")]
    [InlineData("a\nb\n", "a\n b\n")]
    [InlineData("a\n\nbc\n\n", "a\n \n bc\n \n")]
    public void WhenLaterLinesAreIndented_ThenTheFirstAndTheEndStay(string text, string expected)
    {
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var length = Encoding.UTF8.GetBytes(text, line);

        length = LogLine.IndentLaterLines(line, length);

        Assert.Equal(expected, Encoding.UTF8.GetString(line[..length]));
    }

    [Fact]
    public void WhenTheLongestMessageIsOnlyLineEnds_ThenItsIndentedLinesFit()
    {
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var message = new byte[Log.MaximumMessageBytes];
        message.AsSpan().Fill((byte)'\n');
        var length = LogLine.Write(line, LogLevel.Info, default, message, default);

        var indentedLength = LogLine.IndentLaterLines(line, length);

        Assert.Equal(length + message.Length, indentedLength);
        Assert.Equal((byte)'\n', line[indentedLength - 1]);
    }

    [Fact]
    public void GivenALogThatWasUsed_WhenMessagesAreLogged_ThenNoGarbageIsMade()
    {
        unsafe
        {
            Log.Writer = &Ignore;
        }

        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        _ = LogLine.Write(line, LogLevel.Info, DateTime.Now, "Warm"u8, default);
        Log.Info("{0} {1:F2}"u8, 1, 2.0);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < RepeatCount; i++)
        {
            Log.Info("{0} {1:F2}"u8, i, 2.0);
            _ = LogLine.Write(line, LogLevel.Info, DateTime.Now, "Frame"u8, default);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static void Ignore(LogLevel level, StringSpan message)
    {
    }

    private int Read()
    {
        return ++_readCount;
    }
}
