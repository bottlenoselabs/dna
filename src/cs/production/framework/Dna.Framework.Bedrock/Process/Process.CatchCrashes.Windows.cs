// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int KeptStackBytesOnWindows = 256 * 1024;
    private const uint WrongAddressException = 0xC0000005;
    private const uint UnreadablePageException = 0xC0000006;
    private const uint WrongInstructionException = 0xC000001D;
    private const uint FirstArithmeticException = 0xC000008C;
    private const uint ForbiddenInstructionException = 0xC0000096;
    private const uint StackOverflowException = 0xC00000FD;
    private const int AbortSignalOnWindows = 22;
    private const int GoOnToTheNextHandler = 0;

    [SupportedOSPlatform("windows")]
    private static void CatchCrashesOnWindows()
    {
        unsafe
        {
            _ = Kernel32.SetCrashHandler(&HandleCrashOnWindows);
            _ = Kernel32.AddErrorHandler(0, &HandleErrorOnWindows);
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
        var bytes = (uint)KeptStackBytesOnWindows;
        unsafe
        {
            _ = Kernel32.KeepStack(&bytes);
        }
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static int HandleErrorOnWindows(ExceptionPointers* error)
    {
        unsafe
        {
            var stackAddress = (nint)(&error);
            if (IsProcessorErrorOnWindows(error->Exception->Code) && (nuint)(stackAddress - _fiberStacks) < _fiberStacksBytes)
            {
                WriteCrashOnWindows(error);
            }
        }

        return GoOnToTheNextHandler;
    }

    [SupportedOSPlatform("windows")]
    [UnmanagedCallersOnly]
    private static int HandleCrashOnWindows(ExceptionPointers* crash)
    {
        WriteCrashOnWindows(crash);
        return GoOnToTheNextHandler;
    }

    [SupportedOSPlatform("windows")]
    private static bool IsProcessorErrorOnWindows(uint code)
    {
        return code is WrongAddressException
            or UnreadablePageException
            or WrongInstructionException
            or (>= FirstArithmeticException and <= ForbiddenInstructionException)
            or StackOverflowException;
    }

    [SupportedOSPlatform("windows")]
    private static void WriteCrashOnWindows(ExceptionPointers* crash)
    {
        uint code;
        unsafe
        {
            code = crash->Exception->Code;
        }

        if (IsFirstCrash())
        {
            WriteCrash(code switch
            {
                WrongAddressException => "The game crashed: it used memory that isn't its own, such as through a null reference."u8,
                StackOverflowException => "The game crashed: it ran out of stack."u8,
                _ => "The game crashed: it ran an instruction that failed."u8
            });
            unsafe
            {
                WriteCallsToCrashOnWindows(crash->Registers);
            }
        }

        RunAfterCrash();
    }
}
