// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class CrashProcess
{
    public const string Variable = "DNA_TESTS_CRASH";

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
    internal static void ShareTooLargeAState()
    {
        _ = MemoryRegistryFunctions.GetSharedState("TooLarge"u8, MemorySharedStateBytes.SizeBytes + 1, out _);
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
