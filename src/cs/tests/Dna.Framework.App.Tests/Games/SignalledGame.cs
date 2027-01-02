// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

internal partial struct SignalledGame : IApp
{
    public const int SignalFrame = 3;
    public const int MaximumFrameCount = 5000;
    private const int InterruptSignal = 2;

    public static int FrameCount { get; private set; }

    public static int Run()
    {
        FrameCount = 0;
        while (App.BeginFrame(out var frame))
        {
            FrameCount++;
            if (FrameCount == SignalFrame)
            {
                _ = Signal(GetProcessId(), InterruptSignal);
            }

            frame.End();
            System.Threading.Thread.Sleep(1);
        }

        return 0;
    }

    [LibraryImport("libc", EntryPoint = "kill")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int Signal(int process, int signal);

    [LibraryImport("libc", EntryPoint = "getpid")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int GetProcessId();

    public static SignalAction GetInterruptAction()
    {
        SignalAction action;
        unsafe
        {
            _ = ReadAction(InterruptSignal, null, &action);
        }

        return action;
    }

    [LibraryImport("libc", EntryPoint = "sigaction")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static unsafe partial int ReadAction(
        int signal,
        SignalAction* action,
        SignalAction* previous);
}
