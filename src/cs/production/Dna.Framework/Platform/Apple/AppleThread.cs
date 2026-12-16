// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class AppleThread
{
    private const string SystemLibrary = "/usr/lib/libSystem.B.dylib";
    private const nuint StackSize = 8 * 1024 * 1024;
    private const uint UserInteractive = 0x21;

    public static bool IsMain => IsMainThread() != 0;

    public static bool Start(delegate*<void> function, out nint thread)
    {
        unsafe
        {
            ThreadAttributes attributes;
            nint started = 0;
            _ = InitializeAttributes(&attributes);
            _ = SetStackSize(&attributes, StackSize);
            _ = SetQualityOfService(&attributes, UserInteractive, 0);
            var result = CreateThread(&started, &attributes, &Enter, (nint)function);
            _ = DestroyAttributes(&attributes);
            thread = started;
            return result == 0;
        }
    }

    public static void Join(nint thread)
    {
        _ = JoinThread(thread, 0);
    }

    [UnmanagedCallersOnly]
    private static nint Enter(nint function)
    {
        unsafe
        {
            var pool = ObjectiveC.PushAutoreleasePool();
            ((delegate*<void>)function)();
            ObjectiveC.PopAutoreleasePool(pool);
            return 0;
        }
    }

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_main_np")]
    private static safe partial int IsMainThread();

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_attr_init")]
    private static unsafe partial int InitializeAttributes(ThreadAttributes* attributes);

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_attr_destroy")]
    private static unsafe partial int DestroyAttributes(ThreadAttributes* attributes);

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_attr_setstacksize")]
    private static unsafe partial int SetStackSize(ThreadAttributes* attributes, nuint size);

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_attr_set_qos_class_np")]
    private static unsafe partial int SetQualityOfService(
        ThreadAttributes* attributes,
        uint qualityOfService,
        int relativePriority);

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_create")]
    private static unsafe partial int CreateThread(
        nint* thread,
        ThreadAttributes* attributes,
        delegate* unmanaged<nint, nint> function,
        nint argument);

    [LibraryImport(SystemLibrary, EntryPoint = "pthread_join")]
    private static safe partial int JoinThread(nint thread, nint result);
}
