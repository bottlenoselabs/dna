// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class CrashTests
{
    private const string NoCrash = "";
    private const string CrashInTheHandler = "in-the-handler";
    private const string CrashOfAnotherThread = "stack-of-another-thread";
    private const string FailedCheck = "check";
    private const string CrashAtAddress0 = "address-0";
    private const string CrashInALibrary = "library";
    private const string EndedFolder = "ended";
    private const int WaitMilliseconds = 10;
    private const int MaximumWaitCount = 1000;
    private const int MaximumCrashBytes = 1536;
    private const int MaximumCallerBytes = 48;

    private static readonly string[] _arguments = ReadArguments();

    private static bool _isInTheHandler;

    [Theory]
    [InlineData("null")]
    [InlineData("pointer")]
    [InlineData("index")]
    [InlineData("divide")]
    [InlineData(FailedCheck)]
    [InlineData("stack")]
    [InlineData(CrashOfAnotherThread)]
    [InlineData(CrashInTheHandler)]
    [InlineData(CrashAtAddress0)]
    [InlineData(CrashInALibrary)]
    public void WhenAGameCrashes_ThenItsLogSaysSo(string crash)
    {
        if (!TargetPlatform.IsZeroCSharp || !(TargetPlatform.IsMacOS || TargetPlatform.IsWindows))
        {
            Assert.Skip("Only a game built with Zero C#, on Windows or macOS, catches its crashes.");
        }

        if (crash == CrashInTheHandler && !TargetPlatform.IsMacOS)
        {
            Assert.Skip("Only macOS starts the handler again when it crashes too.");
        }

        if (crash == CrashInALibrary && !TargetPlatform.IsWindows)
        {
            Assert.Skip("Only Windows writes which library a game crashed in.");
        }

        var id = "dna-" + Guid.NewGuid().ToString("N")[..16];
        Assert.False(File.SetGameId(Encoding.UTF8.GetBytes(id)).IsError);
        var program = new byte[File.MaximumPathLength];
        var length = File.ReadExecutablePath(program);

        var isStarted = Process.StartProgram(
            program.AsSpan(0, length),
            Encoding.UTF8.GetBytes(nameof(GivenACrashToCause_WhenThisProgramRuns_ThenItCrashes) + "\0" + crash + "\0" + id + "\0--no-catch\0"),
            false);

        Assert.True(isStarted);
        var log = WaitForTheCrash();
        PlayerDataFolder.Delete();
        Assert.Contains(crash == FailedCheck ? "crit: A check" : "crit: The game crashed: ", log, StringComparison.Ordinal);
        Assert.Equal(2, log.Split("crit: ").Length);
        Assert.Equal(TargetPlatform.IsWindows && crash == CrashAtAddress0, log.Contains("\ncrashed at 0x0\n", StringComparison.Ordinal));
        Assert.Equal(crash == CrashInALibrary, log.Contains(".dll +0x", StringComparison.OrdinalIgnoreCase));
        var isFullStack = crash.StartsWith("stack", StringComparison.Ordinal);
        Assert.True(HasCallTo(log, isFullStack ? (nint)(delegate*<int, int>)&UseTheStack : (nint)(delegate*<void>)&Crash, MaximumCrashBytes));
        Assert.True(isFullStack || HasCallTo(log, (nint)(delegate*<void>)&CrashInACall, MaximumCallerBytes));
    }

    [Fact]
    public void GivenACrashToCause_WhenThisProgramRuns_ThenItCrashes()
    {
        if (!TargetPlatform.IsZeroCSharp || _arguments.Length < 3 || _arguments[0] != nameof(GivenACrashToCause_WhenThisProgramRuns_ThenItCrashes))
        {
            return;
        }

        _ = File.SetGameId(Encoding.UTF8.GetBytes(_arguments[2]));
        LogFiles.Start("0.1.0"u8);
        Process.AfterCrash = &End;
        Process.CatchCrashes();
        Span<byte> spareStack = stackalloc byte[Process.SpareStackBytes];
        Process.KeepStackForACrash(spareStack);
        if (_arguments[1] == CrashOfAnotherThread)
        {
            var thread = Thread.Start(&Crash, ThreadWork.Frame);
            thread.Value.Join();
            return;
        }

        CrashInACall();
    }

    private static string[] ReadArguments()
    {
        var bytes = new byte[Process.MaximumArgumentsLength];
        var length = Process.ReadArguments(bytes);
        return Encoding.UTF8.GetString(bytes, 0, Math.Max(length, 0)).Split('\0');
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CrashInACall()
    {
        Crash();
        Console.WriteLine("The program didn't crash.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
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
            case CrashAtAddress0:
                unsafe
                {
                    ((delegate*<void>)(nint)(crash.Length - CrashAtAddress0.Length))();
                }

                break;
            case CrashInALibrary:
                CrashInWindows();
                break;
            case FailedCheck:
                Process.Crash("A check"u8);
                break;
            case "divide":
                Console.WriteLine(1 / (crash.Length - 6));
                break;
            default:
                Console.WriteLine(UseTheStack(0));
                break;
        }
    }

    private static void CrashInWindows()
    {
        if (TargetPlatform.IsWindows)
        {
            unsafe
            {
                Kernel32.GetSystemInfo((SystemInfo*)8);
            }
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
        if (!_isInTheHandler)
        {
            _isInTheHandler = true;
            if (_arguments[1] == CrashInTheHandler)
            {
                Crash();
            }
            else if (_arguments[1] == FailedCheck)
            {
                return;
            }
        }

        File.CloseOpened(Process.LogFile);
        _ = Directory.CreateDirectory(PlayerDataFolder.GetPath(EndedFolder));
        Process.EndAtOnce(1);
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

    private static bool HasCallTo(
        string log,
        nint function,
        int maximumBytes)
    {
        Process.FindProgram();
        var functionOffset = function - Process.ProgramStart;
        var lines = log.Split('\n');
        var callsLine = lines[^2];
        var callsLineParts = callsLine.Split(" +0x");
        var callOffsets = callsLineParts[1..];
        foreach (var callOffset in callOffsets)
        {
            var offset = nint.Parse(callOffset, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            if (offset >= functionOffset && offset < functionOffset + maximumBytes)
            {
                return true;
            }
        }

        return false;
    }

    private static string ReadLog(string folder)
    {
        foreach (var day in Directory.GetDirectories(folder))
        {
            foreach (var file in Directory.GetFiles(day))
            {
                return DotNetFile.ReadAllText(file);
            }
        }

        return NoCrash;
    }
}
