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
}
