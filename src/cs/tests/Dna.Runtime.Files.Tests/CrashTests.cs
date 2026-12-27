// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(Checks))]
public sealed class CrashTests
{
    private const string NoCrash = "";
    private const string CrashInTheHandler = "in-the-handler";
    private const string CrashOfAnotherThread = "stack-of-another-thread";
    private const string EndedFolder = "ended";
    private const int WaitMilliseconds = 10;
    private const int MaximumWaitCount = 1000;

    private static readonly string[] _arguments = ReadArguments();

    private static bool _isInTheHandler;

    [Theory]
    [InlineData("null")]
    [InlineData("pointer")]
    [InlineData("index")]
    [InlineData("divide")]
    [InlineData("stack")]
    [InlineData(CrashOfAnotherThread)]
    [InlineData(CrashInTheHandler)]
    public void WhenAGameCrashes_ThenItsLogSaysSo(string crash)
    {
        if (!TargetPlatform.IsZeroCSharp || !App.HasMessageBox)
        {
            Assert.Skip("Only a game built with Zero C#, on Windows or macOS, catches its crashes.");
        }

        if (crash == CrashInTheHandler && !TargetPlatform.IsMacOS)
        {
            Assert.Skip("Only macOS starts the handler again when it crashes too.");
        }

        var id = "dna-" + Guid.NewGuid().ToString("N")[..16];
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes(id)).IsError);
        var program = new byte[Files.MaximumPathLength];
        var length = Files.ReadExecutablePath(program);

        var isStarted = App.StartProgram(
            program.AsSpan(0, length),
            Encoding.UTF8.GetBytes(nameof(GivenACrashToCause_WhenThisProgramRuns_ThenItCrashes) + "\0" + crash + "\0" + id + "\0--no-catch\0"),
            false);

        Assert.True(isStarted);
        var log = WaitForTheCrash();
        PlayerDataFolder.Delete();
        Assert.Contains("crit: The game crashed: ", log, StringComparison.Ordinal);
    }

    [Fact]
    public void GivenACrashToCause_WhenThisProgramRuns_ThenItCrashes()
    {
        if (!TargetPlatform.IsZeroCSharp || _arguments.Length < 3 || _arguments[0] != nameof(GivenACrashToCause_WhenThisProgramRuns_ThenItCrashes))
        {
            return;
        }

        _ = Files.SetGameId(Encoding.UTF8.GetBytes(_arguments[2]));
        LogFiles.Start("0.1.0"u8);
        App.AfterCrash = &End;
        App.CatchCrashes();
        Span<byte> spareStack = stackalloc byte[App.SpareStackBytes];
        App.KeepStackForACrash(spareStack);
        if (_arguments[1] == CrashOfAnotherThread)
        {
            var thread = Thread.Start(&Crash, ThreadWork.Frame);
            thread.Value.Join();
            return;
        }

        Crash();
    }

    private static string[] ReadArguments()
    {
        var bytes = new byte[App.MaximumArgumentsLength];
        var length = App.ReadArguments(bytes);
        return Encoding.UTF8.GetString(bytes, 0, Math.Max(length, 0)).Split('\0');
    }

    private static void Crash()
    {
        var crash = _arguments[1];
        switch (crash)
        {
            case "null" or CrashInTheHandler:
                Console.WriteLine(GetNothing(crash)!.Length);
                break;
            case "pointer":
                unsafe
                {
                    *(int*)(nint)8 = 1;
                }

                break;
            case "index":
                var items = new int[1];
                Console.WriteLine(items[crash.Length]);
                break;
            case "divide":
                Console.WriteLine(1 / (crash.Length - 6));
                break;
            default:
                Console.WriteLine(UseTheStack(0));
                break;
        }
    }

    private static string? GetNothing(string crash)
    {
        return crash.Length == 0 ? crash : null;
    }

    private static int UseTheStack(int depth)
    {
        Span<int> used = stackalloc int[256];
        used[depth & 255] = depth;
        return UseTheStack(depth + 1) + used[0];
    }

    private static void End()
    {
        if (_arguments[1] == CrashInTheHandler && !_isInTheHandler)
        {
            _isInTheHandler = true;
            Crash();
        }

        Files.CloseOpened(App.LogFile);
        _ = Directory.CreateDirectory(PlayerDataFolder.GetPath(EndedFolder));
        App.EndAtOnce(1);
    }

    private static string WaitForTheCrash()
    {
        var endedFolder = PlayerDataFolder.GetPath(EndedFolder);
        for (var i = 0; i < MaximumWaitCount && !Directory.Exists(endedFolder); i++)
        {
            Thread.Sleep(WaitMilliseconds);
        }

        return Directory.Exists(endedFolder) ? ReadLog(PlayerDataFolder.GetPath("logs")) : NoCrash;
    }

    private static string ReadLog(string folder)
    {
        foreach (var day in Directory.GetDirectories(folder))
        {
            foreach (var file in Directory.GetFiles(day))
            {
                return File.ReadAllText(file);
            }
        }

        return NoCrash;
    }
}
