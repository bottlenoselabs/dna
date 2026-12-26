// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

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
    public void AFileIsNamedAfterTheTimeAndTheVersion(string version, string expected)
    {
        var path = new byte[128];

        var length = LogFiles.WritePath(path, Time, Encoding.UTF8.GetBytes(version));

        Assert.Equal(expected, Encoding.UTF8.GetString(path, 0, length));
        Assert.True(LogFiles.IsDay(path.AsSpan(5, 10)));
        Assert.True(LogFiles.IsName(path.AsSpan(16, length - 16)));
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("09-04-07.txt")]
    [InlineData("09-04-07-032_0.1.0.md")]
    [InlineData("09-04-07-032 copy.txt")]
    [InlineData("09_04_07_032.txt")]
    [InlineData("My game's log.txt")]
    [InlineData("..")]
    public void AnotherFileIsntALog(string name)
    {
        Assert.False(LogFiles.IsName(Encoding.UTF8.GetBytes(name)));
    }

    [Theory]
    [InlineData("2026-12-05 copy")]
    [InlineData("2026-12")]
    [InlineData("2026_12_05")]
    [InlineData("screenshots")]
    [InlineData("..")]
    public void AnotherFolderIsntADay(string name)
    {
        Assert.False(LogFiles.IsDay(Encoding.UTF8.GetBytes(name)));
    }

    [Fact]
    public void OnlyTheOldestLogsAreDeleted()
    {
        string[] logs = ["2026-12-04/10-00-00-000_0.1.0.txt", "2025-01-01/23-00-00-000_0.1.0.txt", "2026-12-05/09-00-00-000_0.1.0.txt", "2024-01-01/mine.txt", "2026-12-04/09-00-00-000_0.1.0.txt"];
        foreach (var log in logs)
        {
            WriteLog(log);
        }

        LogFiles.DeleteOldest(2);

        Assert.True(IsThere(logs[0]));
        Assert.False(IsThere(logs[1]));
        Assert.True(IsThere(logs[2]));
        Assert.True(IsThere(logs[3]));
        Assert.False(IsThere(logs[4]));
    }

    [Fact]
    public void ADayWithoutLogsIsDeleted()
    {
        WriteLog("2025-01-01/10-00-00-000.txt");
        WriteLog("2025-01-02/10-00-00-000.txt");
        WriteLog("2025-01-02/mine.txt");
        WriteLog("2025-01-03/10-00-00-000.txt");

        LogFiles.DeleteOldest(1);

        Assert.False(Directory.Exists(PlayerDataFolder.GetPath("logs/2025-01-01")));
        Assert.True(IsThere("2025-01-02/mine.txt"));
        Assert.True(IsThere("2025-01-03/10-00-00-000.txt"));
    }

    [Fact]
    public void ALogThatCantBeDeletedDoesntKeepTheOthers()
    {
        Assert.False(Files.CreateFolder(FileFolder.PlayerData, "logs/2024-01-01/10-00-00-000.txt"u8).IsError);
        WriteLog("2025-01-01/10-00-00-000.txt");
        WriteLog("2026-01-01/10-00-00-000.txt");

        LogFiles.DeleteOldest(1);

        Assert.True(Directory.Exists(PlayerDataFolder.GetPath("logs/2024-01-01/10-00-00-000.txt")));
        Assert.False(IsThere("2025-01-01/10-00-00-000.txt"));
        Assert.True(IsThere("2026-01-01/10-00-00-000.txt"));
    }

    [Fact]
    public void DeletingLogsThatArentThereDoesNothing()
    {
        LogFiles.DeleteOldest(0);

        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void ALogHasTheVersionAndEachLine()
    {
        LogFiles.Start("0.1.0+2026.12.19.4cc74ea9"u8);
        Log.Info("{0} joined"u8, "Ada"u8);
        Log.Warning("Low on memory"u8);

        var lines = ReadOnlyLog().Split('\n');
        Assert.Equal("Version 0.1.0+2026.12.19.4cc74ea9", lines[0].Split(',')[0]);
        Assert.Equal(" info: Ada joined", lines[1][TimeLength..]);
        Assert.Equal(" warn: Low on memory", lines[2][TimeLength..]);
    }

    [Fact]
    public void AVeryLongVersionStillEndsItsLine()
    {
        var version = new byte[1024];
        version.AsSpan().Fill((byte)'1');

        LogFiles.Start(version);
        Log.Info("Ada joined"u8);

        Assert.Equal(" info: Ada joined", ReadOnlyLog().Split('\n')[1][TimeLength..]);
    }

    [Fact]
    public void AFullLogStopsAndSaysSo()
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
    public void AGameRunsOnWithoutAFileForItsLog()
    {
        Assert.False(Files.Replace(FileFolder.PlayerData, "logs"u8, "A file"u8).IsError);

        LogFiles.Start("0.1.0"u8);

        Assert.False(Log.HasFile);
        Assert.Equal("The game's log isn't kept in a file", Assert.Single(LogMessages.Messages).Split(':')[0]);
    }

    private static void CloseLog()
    {
        if (App.LogFile != 0)
        {
            Files.CloseOpened(App.LogFile);
            Log.StartFile(0);
        }
    }

    private static void WriteLog(string log)
    {
        Assert.False(Files.Replace(FileFolder.PlayerData, Encoding.UTF8.GetBytes("logs/" + log), "Log"u8).IsError);
    }

    private static bool IsThere(string log)
    {
        return File.Exists(PlayerDataFolder.GetPath("logs/" + log));
    }

    private static string ReadOnlyLog()
    {
        CloseLog();
        var day = Assert.Single(Directory.GetDirectories(PlayerDataFolder.GetPath("logs")));
        return File.ReadAllText(Assert.Single(Directory.GetFiles(day)));
    }
}
