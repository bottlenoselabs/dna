// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class LogEntriesTests : IDisposable
{
    private const int ThreadCount = 4;
    private const int MessagesPerThread = 5000;
    private const int LettersPerMessage = 50;

    private static int _startedThreadCount;

    public LogEntriesTests()
    {
        LogMessages.Capture();
        Log.Clear();
    }

    public void Dispose()
    {
        Log.MinimumLevel = LogLevel.Debug;
        Log.Clear();
        LogMessages.Release();
    }

    [Fact]
    public void WhenMessagesAreLogged_ThenTheyAreKeptWithTheirLevelsAndTimes()
    {
        var before = LocalTime.Now;
        Log.Info("{0} joined"u8, "Ada"u8);
        Log.Error("Lost"u8);

        Assert.Equal(["Ada joined", "Lost"], ReadAll());
        Assert.True(Log.TryGetEntry(Log.FirstEntryNumber, default, out var first));
        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var last));
        Assert.Equal((LogLevel.Info, LogLevel.Error), (first.Level, last.Level));
        Assert.Equal((1, 0), (first.Count, first.MessageBytes));
        Assert.InRange(first.Time.Ticks, before.Ticks, last.Time.Ticks);
    }

    [Fact]
    public void GivenACharacterThatIsNotWholeInTheRoom_WhenALongMessageIsKept_ThenTheCharacterIsLeftOut()
    {
        var letters = new string('a', Log.MaximumMessageBytes - 1);

        Log.Info(Encoding.UTF8.GetBytes(letters + "é"));

        Assert.Equal([letters], ReadAll());
    }

    [Fact]
    public void GivenAMessageThatIsTooLong_WhenItIsRepeated_ThenItIsOneEntryWithACount()
    {
        var message = Encoding.UTF8.GetBytes(new string('a', Log.MaximumMessageBytes + 1));

        for (var i = 0; i < 3; i++)
        {
            Log.Warning(message);
        }

        Assert.Equal(Log.FirstEntryNumber, Log.LastEntryNumber);
        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var entry));
        Assert.Equal(3, entry.Count);
    }

    [Fact]
    public void WhenAMessageIsRepeated_ThenItIsOneEntryWithACount()
    {
        for (var i = 0; i < 3; i++)
        {
            Log.Warning("Slow"u8);
        }

        Log.Error("Slow"u8);
        Log.Warning("Slow"u8);

        Assert.Equal(["Slow", "Slow", "Slow"], ReadAll());
        Assert.True(Log.TryGetEntry(Log.FirstEntryNumber, default, out var first));
        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var last));
        Assert.Equal((3, 1), (first.Count, last.Count));
    }

    [Fact]
    public void WhenAMessageIsLogged_ThenItsEntryHasTheFileAndLine()
    {
        Log.Info("Whole"u8);
        Log.Info("{0} joined"u8, "Ada"u8);

        Assert.True(Log.TryGetEntry(Log.FirstEntryNumber, default, out var first));
        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var last));
        Assert.Equal("LogEntriesTests.cs", Encoding.UTF8.GetString(first.CallSite.File.AsUtf8()));
        Assert.Equal("LogEntriesTests.cs", Encoding.UTF8.GetString(last.CallSite.File.AsUtf8()));
        Assert.True(first.CallSite.Line > 0);
        Assert.Equal(first.CallSite.Line + 1, last.CallSite.Line);
    }

    [Fact]
    public void WhenTheSameMessageIsLoggedFromTwoPlaces_ThenItIsTwoEntries()
    {
        Log.Warning("Slow"u8);
        Log.Warning("Slow"u8);

        Assert.Equal(["Slow", "Slow"], ReadAll());
    }

    [Fact]
    public void WhenAMessageIsLoggedWithoutAPlace_ThenItsEntryHasNone()
    {
        Log.Info("Lost"u8, default(LogCallSite));

        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var entry));
        Assert.False(entry.CallSite.IsKnown);
    }

    [Fact]
    public void WhenACallSiteIsAMessagesLastValue_ThenItIsWrittenInTheMessage()
    {
        long id = 0;
        Log.Info("From {0}"u8, MemoryCallSite.Get(ref id, "Storm.cs"u8, 7));

        Assert.Equal(["From Storm.cs:7"], ReadAll());
    }

    [Fact]
    public void GivenAMessage_WhenItIsRepeatedLater_ThenItsEntryHasTheLaterTime()
    {
        Log.Warning("Slow"u8);
        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var first));
        var later = LocalTime.Now;
        while (later <= first.Time)
        {
            later = LocalTime.Now;
        }

        Log.Warning("Slow"u8);

        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, default, out var last));
        Assert.InRange(last.Time.Ticks, later.Ticks, LocalTime.Now.Ticks);
    }

    [Fact]
    public void GivenAMinimumLevel_WhenAMessageBelowItIsLogged_ThenItIsNotKept()
    {
        Log.MinimumLevel = LogLevel.Error;

        Log.Warning("Hidden"u8);

        Assert.Empty(ReadAll());
    }

    [Fact]
    public void WhenMoreMessagesAreLoggedThanAreKept_ThenOnlyTheLastAreKept()
    {
        for (var i = 0; i < Log.MaximumEntryCount + 10; i++)
        {
            Log.Info("{0}"u8, i);
        }

        var messages = ReadAll();
        Assert.Equal(Log.MaximumEntryCount, messages.Count);
        Assert.Equal(("10", $"{Log.MaximumEntryCount + 9}"), (messages[0], messages[^1]));
        Assert.False(Log.TryGetEntry(Log.FirstEntryNumber - 1, default, out _));
        Assert.False(Log.TryGetEntry(Log.LastEntryNumber + 1, default, out _));
    }

    [Theory]
    [InlineData(4096)]
    [InlineData(4095)]
    [InlineData(3000)]
    [InlineData(777)]
    public void WhenLongMessagesAreLogged_ThenTheyPushOutOldOnesAndStayWhole(int length)
    {
        var expected = new List<string>();
        for (var i = 0; i < 200; i++)
        {
            var text = new string((char)('a' + (i % 26)), length - (i % 3));
            expected.Add(text);
            Log.Info(Encoding.UTF8.GetBytes(text));
        }

        var messages = ReadAll();

        Assert.InRange(messages.Count, (LogText.SizeBytes / length) - 1, LogText.SizeBytes / (length - 2));
        Assert.Equal(expected[^messages.Count..], messages);
    }

    [Fact]
    public void GivenAnEntry_WhenTheLogIsCleared_ThenNoEntryIsKept()
    {
        Log.Info("Old"u8);

        Log.Clear();

        Assert.Empty(ReadAll());
    }

    [Fact]
    public void GivenAClearedLog_WhenAMessageIsLogged_ThenItIsTheOnlyEntry()
    {
        Log.Info("Old"u8);
        Log.Clear();

        Log.Info("Old"u8);

        Assert.Equal(["Old"], ReadAll());
    }

    [Fact]
    public void GivenErrorsThatWerePushedOut_WhenTheEntriesAreCounted_ThenTheErrorsAreIncluded()
    {
        Log.Error("Lost"u8);
        Log.Error("Lost"u8);
        for (var i = 0; i < Log.MaximumEntryCount; i++)
        {
            Log.Info("{0}"u8, i);
        }

        Assert.DoesNotContain("Lost", ReadAll());
        Assert.Equal((2, Log.MaximumEntryCount, 0), (Log.GetCount(LogLevel.Error), Log.GetCount(LogLevel.Info), Log.GetCount(LogLevel.Warning)));
        Assert.Equal(0, Log.GetCount(LogLevel.None));
    }

    [Fact]
    public void GivenErrorsThatWerePushedOut_WhenTheLogIsCleared_ThenTheCountsAreZero()
    {
        Log.Error("Lost"u8);
        for (var i = 0; i < Log.MaximumEntryCount; i++)
        {
            Log.Info("{0}"u8, i);
        }

        Log.Clear();

        Assert.Equal((0, 0), (Log.GetCount(LogLevel.Error), Log.GetCount(LogLevel.Info)));
    }

    [Fact]
    public void GivenTooLittleRoom_WhenAnEntryIsRead_ThenItsMessageIsCutAtAWholeCharacter()
    {
        Log.Info("aéb"u8);
        Span<byte> room = stackalloc byte[2];

        Assert.True(Log.TryGetEntry(Log.LastEntryNumber, room, out var entry));

        Assert.Equal(1, entry.MessageBytes);
        Assert.Equal((byte)'a', room[0]);
    }

    [Fact]
    public void WhenThreadsLogAtTheSameTime_ThenEveryMessageIsCountedAndWhole()
    {
        _startedThreadCount = 0;
        var threads = new Thread[ThreadCount];
        unsafe
        {
            for (var i = 0; i < ThreadCount; i++)
            {
                threads[i] = Thread.Start(&LogOnThread, ThreadWork.Frame).Value;
            }
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Assert.Equal(ThreadCount * MessagesPerThread, Log.GetCount(LogLevel.Info));
        var messages = ReadAll();
        Assert.Equal(Log.MaximumEntryCount, messages.Count);
        foreach (var message in messages)
        {
            Assert.Equal(new string(message[0], LettersPerMessage), message[..LettersPerMessage]);
        }
    }

    private static void LogOnThread()
    {
        var letter = (char)('a' + Interlocked.Increment(ref _startedThreadCount) - 1);
        var backOff = default(ThreadBackOff);
        while (Volatile.Read(ref _startedThreadCount) < ThreadCount)
        {
            backOff.Wait();
        }

        var letters = new string(letter, LettersPerMessage);
        for (var number = 0; number < MessagesPerThread; number++)
        {
            Log.Info(Encoding.UTF8.GetBytes($"{letters}{number}"));
        }
    }

    private static List<string> ReadAll()
    {
        var messages = new List<string>();
        var message = new byte[Log.MaximumMessageBytes];
        for (var number = Log.FirstEntryNumber; number <= Log.LastEntryNumber; number++)
        {
            Assert.True(Log.TryGetEntry(number, message, out var entry));
            messages.Add(Encoding.UTF8.GetString(message, 0, entry.MessageBytes));
        }

        return messages;
    }
}
