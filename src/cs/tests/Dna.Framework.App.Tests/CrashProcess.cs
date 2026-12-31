// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class CrashProcess
{
    public const string Variable = "DNA_TESTS_CRASH";

    public static string GetGameId(int processId)
    {
        return $"dna.tests.crash.{processId}";
    }

    [ModuleInitializer]
    internal static void CrashIfAsked()
    {
        var crash = Environment.GetEnvironmentVariable(Variable);
        if (crash != null && TargetPlatform.IsMacOS)
        {
            MacCrashReports.TurnOffForThisProcess();
        }

        switch (crash)
        {
            case nameof(FailACheck):
                FailACheck();
                break;
            case nameof(FailACheckWithALog):
                FailACheckWithALog();
                break;
            case nameof(FailACheckInAGame):
                FailACheckInAGame();
                break;
            case nameof(ShareTooLargeAState):
                ShareTooLargeAState();
                break;
            case nameof(InitializeTheGpuInALibrary):
                InitializeTheGpuInALibrary();
                break;
            case nameof(ShutDownTheGpuInALibrary):
                ShutDownTheGpuInALibrary();
                break;
            case nameof(MakeATextureInALibrary):
                MakeATextureInALibrary();
                break;
            case nameof(DestroyAGamesTextureInALibrary):
                DestroyAGamesTextureInALibrary();
                break;
            case nameof(ReadAGamesTextureInALibrary):
                ReadAGamesTextureInALibrary();
                break;
            default:
                return;
        }

        Environment.Exit(0);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void FailACheck()
    {
        Checks.Fail("This check fails on purpose."u8);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void FailACheckWithALog()
    {
        _ = Files.SetGameId(Encoding.UTF8.GetBytes(GetGameId(Environment.ProcessId)));
        LogFiles.Start("0.1.0"u8);
        Log.Error("The last line."u8);
        Checks.Fail("This check fails with a log."u8);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void FailACheckInAGame()
    {
        var automation = new AppAutomationOptions
        {
            FrameTime = TimeSpan.FromMilliseconds(10),
            FrameCount = CrashingGame.LastFrame
        };
        var appOptions = new AppOptions
        {
            Id = "dna.tests"u8,
            HasWindow = false,
            Width = 16,
            Height = 16,
            Automation = automation
        };
        _ = App.Run<CrashingGame>(appOptions);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void ShareTooLargeAState()
    {
        _ = MemoryRegistryFunctions.GetSharedState(
            "TooLarge"u8,
            0,
            MemorySharedStateBytes.SizeBytes + 1,
            out _);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void InitializeTheGpuInALibrary()
    {
        TestMemory.InitializeShared();
        GamesTexture.CreateTable();
        _ = GpuDevice.Initialize(default);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void ShutDownTheGpuInALibrary()
    {
        TestMemory.InitializeShared();
        GamesTexture.CreateTable();
        GpuDevice.Shutdown();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void MakeATextureInALibrary()
    {
        TestMemory.InitializeShared();
        GamesTexture.CreateTable();
        _ = GpuDevice.CreateRenderTexture(1, 1, GpuFormat.Rgba8Unorm);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void DestroyAGamesTextureInALibrary()
    {
        TestMemory.InitializeShared();
        GamesTexture.Create(1, 1).Destroy();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void ReadAGamesTextureInALibrary()
    {
        TestMemory.InitializeShared();
        GamesTexture.Create(1, 1).ReadPixels(stackalloc byte[GpuTexture.BytesPerPixel]);
    }
}
