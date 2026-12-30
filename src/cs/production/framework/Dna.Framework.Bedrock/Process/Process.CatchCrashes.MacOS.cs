// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int IllegalInstructionSignal = 4;
    private const int TrapSignal = 5;
    private const int AbortSignal = 6;
    private const int ArithmeticSignal = 8;
    private const int BusSignal = 10;
    private const int MemorySignal = 11;
    private const int OnSignalStackFlag = 0x1;
    private const int WithContextFlag = 0x40;
    private const int NoSignalStackFlag = 0x4;
    private const int SetMask = 3;
    private const nint DefaultAction = 0;

    [SupportedOSPlatform("macos")]
    private static void CatchCrashesOnMacOS()
    {
        ReadOnlySpan<int> signals = [IllegalInstructionSignal, TrapSignal, AbortSignal, ArithmeticSignal, BusSignal, MemorySignal];
        foreach (var signal in signals)
        {
            unsafe
            {
                delegate* unmanaged<int, nint, SignalContext*, void> handler = &HandleCrashOnMacOS;
                var action = new SignalAction
                {
                    Handler = (nint)handler,
                    Flags = OnSignalStackFlag | WithContextFlag
                };
                _ = MacOS.ChangeSignalAction(signal, &action, null);
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private static void KeepStackForACrashOnMacOS(Span<byte> spareStack)
    {
        fixed (byte* start = spareStack)
        {
            unsafe
            {
                var stack = new SignalStack
                {
                    Start = (nint)start,
                    Bytes = (nuint)spareStack.Length,
                    Flags = spareStack.IsEmpty ? NoSignalStackFlag : 0
                };
                _ = MacOS.ChangeSignalStack(&stack, null);
            }
        }
    }

    [SupportedOSPlatform("macos")]
    [UnmanagedCallersOnly]
    private static void HandleCrashOnMacOS(
        int signal,
        nint information,
        SignalContext* context)
    {
        UnblockSignals();
        if (IsFirstCrash())
        {
            WriteCrash(signal switch
            {
                BusSignal or MemorySignal => "The game crashed: it used memory that isn't its own, such as through a null reference, or ran out of stack."u8,
                AbortSignal => EndedItself,
                _ => "The game crashed: it ran an instruction that failed."u8
            });
            WriteCallsToCrashOnMacOS(context);
        }

        RunAfterCrash();
        UseDefaultAction(signal);
        _ = MacOS.RaiseSignal(signal);
    }

    [SupportedOSPlatform("macos")]
    private static void UnblockSignals()
    {
        var noSignals = 0u;
        unsafe
        {
            _ = MacOS.ChangeSignalMask(SetMask, &noSignals, null);
        }
    }

    [SupportedOSPlatform("macos")]
    private static void UseDefaultAction(int signal)
    {
        var action = new SignalAction { Handler = DefaultAction };
        unsafe
        {
            _ = MacOS.ChangeSignalAction(signal, &action, null);
        }
    }
}
