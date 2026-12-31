// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

[SupportedOSPlatform("macos")]
internal static partial class MacCrashReports
{
    private const uint CorpseNotifyMask = 1 << 13;
    private const uint NoPort = 0;
    private const int DefaultBehavior = 1;
    private const int NoThreadState = 5;

    public static void TurnOffForThisProcess()
    {
        var error = SetExceptionPorts(
            GetCurrentTask(),
            CorpseNotifyMask,
            NoPort,
            DefaultBehavior,
            NoThreadState);
        if (error != 0)
        {
            throw new InvalidOperationException($"macOS didn't turn off this process's crash reports: error {error}.");
        }
    }

    [LibraryImport("libSystem.dylib", EntryPoint = "mach_task_self")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial uint GetCurrentTask();

    [LibraryImport("libSystem.dylib", EntryPoint = "task_set_exception_ports")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int SetExceptionPorts(
        uint task,
        uint exceptionMask,
        uint port,
        int behavior,
        int threadState);
}
