// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class App
{
    private const uint KeptStackBytesOnWindows = 256 * 1024;
    private const uint WrongAddressException = 0xC0000005;
    private const uint StackOverflowException = 0xC00000FD;
    private const int AbortSignalOnWindows = 22;
    private const int GoOnToTheNextHandler = 0;

    [SupportedOSPlatform("windows")]
    private static void CatchCrashesOnWindows()
    {
        unsafe
        {
            _ = Kernel32.SetCrashHandler(&HandleCrashOnWindows);
        }

        CatchAbortOnWindows();
    }

    [SupportedOSPlatform("windows")]
    private static void CatchAbortOnWindows()
    {
        unsafe
        {
            _ = WindowsC.SetSignalHandler(AbortSignalOnWindows, &HandleAbortOnWindows);
        }
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static void HandleAbortOnWindows(int signal)
    {
        CatchAbortOnWindows();
        if (IsFirstCrash())
        {
            WriteCrash(EndedItself);
            WriteCallsToHere();
        }

        RunAfterCrash();
    }

    [SupportedOSPlatform("windows")]
    private static void KeepStackForACrashOnWindows()
    {
        var bytes = KeptStackBytesOnWindows;
        unsafe
        {
            _ = Kernel32.KeepStack(&bytes);
        }
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static int HandleCrashOnWindows(ExceptionRecord** crash)
    {
        ExceptionRecord exception;
        unsafe
        {
            exception = **crash;
        }

        if (IsFirstCrash())
        {
            WriteCrash(exception.Code switch
            {
                WrongAddressException => "The game crashed: it used memory that isn't its own, such as through a null reference."u8,
                StackOverflowException => "The game crashed: it ran out of stack."u8,
                _ => "The game crashed: it ran an instruction that failed."u8
            });
            WriteCallsToCrashOnWindows(exception.Address);
            unsafe
            {
                WriteCrashDetails((nint*)crash);
            }
        }

        RunAfterCrash();
        return GoOnToTheNextHandler;
    }
}
