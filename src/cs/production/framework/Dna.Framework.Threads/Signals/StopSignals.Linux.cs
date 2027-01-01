// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class StopSignals
{
    private static nint _interruptHandler;
    private static nint _terminateHandler;

    [SupportedOSPlatform("linux")]
    private static void InitializeOnLinux()
    {
        unsafe
        {
            delegate* unmanaged<int, void> handler = &OnSignal;
            _interruptHandler = Unix.SetSignalAction(InterruptSignal, (nint)handler);
            _terminateHandler = Unix.SetSignalAction(TerminateSignal, (nint)handler);
        }
    }

    [SupportedOSPlatform("linux")]
    private static void ShutdownOnLinux()
    {
        _ = Unix.SetSignalAction(InterruptSignal, _interruptHandler);
        _ = Unix.SetSignalAction(TerminateSignal, _terminateHandler);
    }

    [SupportedOSPlatform("linux")]
    [UnmanagedCallersOnly]
    private static void OnSignal(int signal)
    {
        _ = Request();
        _ = Unix.SetSignalAction(InterruptSignal, DefaultAction);
        _ = Unix.SetSignalAction(TerminateSignal, DefaultAction);
    }
}
