// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Native;

internal static partial class MacOS
{
    private const int MaximumVersionLength = 32;

    [SupportedOSPlatform("macos")]
    public static int GetMajorVersion()
    {
        Span<byte> version = stackalloc byte[MaximumVersionLength];
        var size = (nuint)version.Length;
        fixed (byte* name = "kern.osproductversion\0"u8)
        {
            fixed (byte* bytes = version)
            {
                unsafe
                {
                    if (ReadSystemValue(name, bytes, &size, null, 0) != 0)
                    {
                        return 0;
                    }
                }
            }
        }

        return Utf8.ReadInteger(version, out int major) > 0 ? major : 0;
    }

    [LibraryImport(NativeLibraries.System, EntryPoint = "sysctlbyname")]
    public static unsafe partial int ReadSystemValue(
        byte* name,
        void* value,
        nuint* size,
        void* newValue,
        nuint newSize);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "mach_host_self")]
    public static safe partial uint GetHost();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "host_statistics64")]
    public static unsafe partial int GetHostStatistics(
        uint host,
        int flavor,
        VmStatistics64* statistics,
        uint* count);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "sigaction")]
    public static unsafe partial int ChangeSignalAction(
        int signal,
        SignalAction* action,
        SignalAction* previous);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pthread_sigmask")]
    public static unsafe partial int ChangeSignalMask(
        int change,
        uint* signals,
        uint* previous);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "raise")]
    public static safe partial int RaiseSignal(int signal);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_main_np")]
    public static safe partial int IsMainThread();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_set_qos_class_self_np")]
    public static safe partial int SetThreadQualityOfService(
        uint qualityOfService,
        int relativePriority);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "pthread_threadid_np")]
    public static unsafe partial int GetThreadId(
        nint thread,
        ulong* id);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wait_on_address")]
    public static unsafe partial int WaitOnAddress(
        int* address,
        ulong value,
        nuint size,
        uint flags);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wait_on_address_with_timeout")]
    public static unsafe partial int WaitOnAddressWithTimeout(
        int* address,
        ulong value,
        nuint size,
        uint flags,
        uint clock,
        ulong timeoutNanoseconds);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wake_by_address_any")]
    public static unsafe partial int WakeOneByAddress(
        int* address,
        nuint size,
        uint flags);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wake_by_address_all")]
    public static unsafe partial int WakeAllByAddress(
        int* address,
        nuint size,
        uint flags);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_NSGetExecutablePath")]
    public static unsafe partial int GetExecutablePath(
        byte* path,
        uint* size);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.Carbon, EntryPoint = "LMGetKbdType")]
    public static safe partial byte GetKeyboardType();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.Carbon, EntryPoint = "KBGetLayoutType")]
    public static safe partial int GetKeyboardLayoutType(short keyboardType);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.Carbon, EntryPoint = "TISCopyCurrentKeyboardLayoutInputSource")]
    public static safe partial nint CopyKeyboardLayout();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.Carbon, EntryPoint = "TISGetInputSourceProperty")]
    public static safe partial nint GetKeyboardLayoutProperty(nint layout, nint property);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.CoreFoundation, EntryPoint = "CFDataGetBytePtr")]
    public static safe partial nint GetBytes(nint data);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.Carbon, EntryPoint = "UCKeyTranslate")]
    public static unsafe partial int TranslateKey(
        nint layoutData,
        ushort code,
        ushort action,
        uint modifiers,
        uint keyboardType,
        uint options,
        uint* deadKeys,
        nuint mostCharacters,
        nuint* characterCount,
        char* characters);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_NSGetEnviron")]
    public static unsafe partial byte*** GetEnvironment();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_exit")]
    public static safe partial void EndProcess(int exitCode);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.CoreFoundation, EntryPoint = "CFStringCreateWithBytes")]
    public static unsafe partial nint CreateString(
        nint allocator,
        byte* bytes,
        nint count,
        uint encoding,
        byte hasByteOrderMark);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.CoreFoundation, EntryPoint = "CFUserNotificationDisplayAlert")]
    public static unsafe partial int ShowAlert(
        double timeoutSeconds,
        nuint level,
        nint icon,
        nint sound,
        nint localization,
        nint title,
        nint text,
        nint defaultButton,
        nint alternateButton,
        nint otherButton,
        nuint* response);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "sigaltstack")]
    public static unsafe partial int ChangeSignalStack(SignalStack* stack, SignalStack* previous);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_NSGetMachExecuteHeader")]
    public static safe partial nint GetProgramHeader();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "getsegmentdata")]
    public static unsafe partial nint GetSegment(
        nint header,
        byte* name,
        nuint* bytes);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "backtrace")]
    public static unsafe partial int ReadCalls(nint* calls, int count);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_NSGetArgc")]
    public static unsafe partial int* GetArgumentCount();

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_NSGetArgv")]
    public static unsafe partial byte*** GetArguments();
}
