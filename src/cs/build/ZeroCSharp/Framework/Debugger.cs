// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace System.Diagnostics;

internal static partial class Debugger
{
    private const int SignalTrap = 5;
    private const int KernelNames = 1;
    private const int KernelProcess = 14;
    private const int KernelProcessById = 1;
    private const int MacOSProcessInfoSize = 648;
    private const int MacOSProcessFlagsOffset = 32;
    private const int MacOSProcessTraced = 0x800;
    private const int LinuxStatusMaximumSize = 4096;

    public static bool IsAttached
    {
        get
        {
            if (OperatingSystem.IsWindows())
            {
                return IsDebuggerPresent() != 0;
            }

            if (OperatingSystem.IsMacOS())
            {
                return IsTracedOnMacOS();
            }

            return OperatingSystem.IsLinux() && IsTracedOnLinux();
        }
    }

    public static void Break()
    {
        if (OperatingSystem.IsWindows())
        {
            DebugBreak();
            return;
        }

        _ = Raise(SignalTrap);
    }

    private static bool IsTracedOnMacOS()
    {
        Span<int> name = [KernelNames, KernelProcess, KernelProcessById, GetProcessId()];
        Span<byte> info = stackalloc byte[MacOSProcessInfoSize];
        var size = (nuint)info.Length;
        fixed (int* nameValues = name)
        {
            fixed (byte* infoBytes = info)
            {
                unsafe
                {
                    if (Sysctl(nameValues, (uint)name.Length, infoBytes, &size, null, 0) != 0)
                    {
                        return false;
                    }
                }
            }
        }

        unsafe
        {
            var flags = Unsafe.ReadUnaligned<int>(ref info[MacOSProcessFlagsOffset]);
            return (flags & MacOSProcessTraced) != 0;
        }
    }

    [SupportedOSPlatform("linux")]
    private static bool IsTracedOnLinux()
    {
        Span<byte> status = stackalloc byte[LinuxStatusMaximumSize];
        var opened = Files.OpenWithoutLog(FileFolder.System, "/proc/self/status"u8);
        if (opened.IsError)
        {
            return false;
        }

        var reader = opened.Value;
        var read = reader.Read(status, 0);
        reader.Close();
        if (read.IsError || read.Value == 0)
        {
            return false;
        }

        var text = status[..read.Value];
        var key = "TracerPid:"u8;
        var start = text.IndexOf(key);
        if (start < 0)
        {
            return false;
        }

        var value = text[(start + key.Length)..].TrimStart(" \t"u8);
        return StringUtf8.ReadInteger(value, out int tracer) > 0 && tracer != 0;
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "getpid")]
    private static safe partial int GetProcessId();

    [LibraryImport(NativeLibraries.System, EntryPoint = "sysctl")]
    private static unsafe partial int Sysctl(
        int* name,
        uint nameLength,
        void* value,
        nuint* size,
        void* newValue,
        nuint newSize);

    [LibraryImport(NativeLibraries.C, EntryPoint = "raise")]
    private static safe partial int Raise(int signal);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "IsDebuggerPresent")]
    private static safe partial int IsDebuggerPresent();

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "DebugBreak")]
    private static safe partial void DebugBreak();
}
