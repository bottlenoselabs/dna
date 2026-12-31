// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class LogFilesTests : IDisposable
{
    private const int TimeLength = 12;

    private static readonly DateTime Time = new(2026, 12, 5, 9, 4, 7, 32);

    public LogFilesTests()
    {
        LogMessages.Capture();
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    public void Dispose()
    {
        CloseLog();
        Log.IsReadByAProgram = false;
        LogMessages.Release();
        PlayerDataFolder.Delete();
    }

    [Theory]
    [InlineData("0.1.0+2026.12.19.4cc74ea9", "logs/2026-12-05/09-04-07-032_0.1.0+2026.12.19.4cc74ea9.txt")]
    [InlineData("1.0.0-beta.2", "logs/2026-12-05/09-04-07-032_1.0.0-beta.2.txt")]
    [InlineData("", "logs/2026-12-05/09-04-07-032.txt")]
    [InlineData("feature/x", "logs/2026-12-05/09-04-07-032.txt")]
    [InlineData("C:1", "logs/2026-12-05/09-04-07-032.txt")]
    [InlineData("0123456789.0123456789.0123456789.0123456789.0123456789.0123456789", "logs/2026-12-05/09-04-07-032.txt")]
    public void WhenALogsPathIsWritten_ThenItHasTheTimeAndTheVersionIfAFileCanHaveIt(string version, string expected)
    {
        var path = new byte[128];

        var length = LogFiles.WritePath(path, Time, Encoding.UTF8.GetBytes(version));

        Assert.Equal(expected, Encoding.UTF8.GetString(path, 0, length));
    }

    [Fact]
    public void WhenThereIsNoLogYet_ThenItsFolderIsNotWritten()
    {
        var folder = new byte[Files.MaximumPathLength];

        Assert.Equal(0, LogFiles.WriteFolder(folder));
    }

    [Fact]
    public void GivenALog_WhenItsFolderIsWritten_ThenItIsWhereThePlayerFindsTheLog()
    {
        var folder = new byte[Files.MaximumPathLength];
        LogFiles.Start("0.1.0"u8);

        var length = LogFiles.WriteFolder(folder);

        Assert.Equal(PlayerDataFolder.GetPath("logs"), Encoding.UTF8.GetString(folder, 0, length));
    }

    [Theory]
    [InlineData(@"\\?\C:\Users\Ada\logs", @"C:\Users\Ada\logs")]
    [InlineData(@"\\?\UNC\server\Ada\logs", @"\\server\Ada\logs")]
    [InlineData("/Users/Ada/logs", "/Users/Ada/logs")]
    public void WhenALongPathsPrefixIsRemoved_ThenThePathIsOneAPlayerCanOpen(string systemPath, string expected)
    {
        var path = Encoding.UTF8.GetBytes(systemPath);

        var length = LogFiles.RemoveLongPathPrefix(path);

        Assert.Equal(expected, Encoding.UTF8.GetString(path, 0, length));
    }

    [Fact]
    public void GivenALogThatStarted_WhenMessagesAreLogged_ThenItHasTheVersionAndEachLine()
    {
        LogFiles.Start("0.1.0+2026.12.19.4cc74ea9"u8);
        Log.Info("{0} joined"u8, "Ada"u8);
        Log.Warning("Low on memory"u8);

        var lines = ReadOnlyLog().Split('\n');
        Assert.Equal("Version 0.1.0+2026.12.19.4cc74ea9", lines[0].Split(',')[0]);
        Assert.Equal(" info: Ada joined", lines[1][TimeLength..]);
        Assert.Equal(" warn: Low on memory", lines[2][TimeLength..]);
    }

    [Theory]
    [InlineData(true, " warn (Systems/Storm.cs:41): Low on memory\n  Close a game\n")]
    [InlineData(false, " warn: Low on memory\n Close a game\n")]
    public void GivenAProgramReadsTheLogOrNot_WhenAMessageIsLogged_ThenItHasItsCallSiteAndLaterLinesAreIndentedOnlyForAProgram(bool isReadByAProgram, string expected)
    {
        TestMemory.InitializeShared();
        LogFiles.Start("0.1.0"u8);
        Log.IsReadByAProgram = isReadByAProgram;
        var id = 0L;

        Log.Write(LogLevel.Warning, "Low on memory\n Close a game"u8, LogCallSite.Get(ref id, "Systems/Storm.cs"u8, 41));

        Assert.Equal(expected, ReadOnlyLog().Split('\n', 2)[1][TimeLength..]);
    }

    [Fact]
    public void GivenOldLogs_WhenANewLogStarts_ThenTheyAreKept()
    {
        for (var day = 10; day < 30; day++)
        {
            Assert.False(Files.Replace(FileFolder.PlayerData, Encoding.UTF8.GetBytes($"logs/2025-01-{day}/10-00-00-000.txt"), "Log"u8).IsError);
        }

        LogFiles.Start("0.1.0"u8);

        for (var day = 10; day < 30; day++)
        {
            Assert.True(File.Exists(PlayerDataFolder.GetPath($"logs/2025-01-{day}/10-00-00-000.txt")));
        }
    }

    [Fact]
    public void GivenAVeryLongVersion_WhenALogStarts_ThenTheVersionStillEndsItsLine()
    {
        var version = new byte[1024];
        version.AsSpan().Fill((byte)'1');

        LogFiles.Start(version);
        Log.Info("Ada joined"u8);

        Assert.Equal(" info: Ada joined", ReadOnlyLog().Split('\n')[1][TimeLength..]);
    }

    [Fact]
    public void GivenAFullLog_WhenMoreIsLogged_ThenItStopsAndSaysSoOnce()
    {
        LogFiles.Start("0.1.0"u8);
        var message = new byte[Log.MaximumMessageBytes];
        message.AsSpan().Fill((byte)'a');
        for (var written = 0L; written < Log.MaximumFileBytes; written += message.Length)
        {
            Log.Error(message);
        }

        Log.Error("Too late"u8);
        Log.Error("Too late"u8);

        var log = ReadOnlyLog();
        Assert.True(log.Length <= Log.MaximumFileBytes + 256);
        Assert.Equal(["The log is full, so the lines from here on are left out.", string.Empty], log.Split('\n')[^2..]);
    }

    [Fact]
    public void GivenAFileWhereTheLogsFolderGoes_WhenALogStarts_ThenThereIsNoneAndAMessageSaysSo()
    {
        Assert.False(Files.Replace(FileFolder.PlayerData, "logs"u8, "A file"u8).IsError);

        LogFiles.Start("0.1.0"u8);

        Assert.False(Log.HasFile);
        Assert.Equal("The game's log isn't kept in a file", Assert.Single(LogMessages.Messages).Split(':')[0]);
    }

    private static void CloseLog()
    {
        if (Process.LogFile != 0)
        {
            Files.CloseOpened(Process.LogFile);
            Log.StartFile(0);
        }
    }

    private static string ReadOnlyLog()
    {
        CloseLog();
        var day = Assert.Single(Directory.GetDirectories(PlayerDataFolder.GetPath("logs")));
        return File.ReadAllText(Assert.Single(Directory.GetFiles(day)));
    }
}
