// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Native;

[SupportedOSPlatform("browser")]
internal static partial class Browser
{
    public static int ReadFileAt(
        int descriptor,
        Span<byte> destination,
        long offset)
    {
        var length = 0;
        fixed (byte* start = destination)
        {
            while (length < destination.Length)
            {
                unsafe
                {
                    var count = ReadPart(descriptor, start + length, destination.Length - length, offset + length);
                    if (count < 0)
                    {
                        return -1;
                    }

                    if (count == 0)
                    {
                        return length;
                    }

                    length += (int)count;
                }
            }
        }

        return length;
    }

    public static bool WriteDescriptor(int descriptor, ReadOnlySpan<byte> bytes)
    {
        var length = 0;
        fixed (byte* start = bytes)
        {
            while (length < bytes.Length)
            {
                unsafe
                {
                    var count = WritePart(descriptor, start + length, bytes.Length - length);
                    if (count <= 0)
                    {
                        return false;
                    }

                    length += (int)count;
                }
            }
        }

        return true;
    }

    [LibraryImport(NativeLibraries.C, EntryPoint = "pread")]
    private static unsafe partial nint ReadPart(
        int descriptor,
        byte* buffer,
        nint count,
        long offset);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    private static unsafe partial nint WritePart(
        int descriptor,
        byte* buffer,
        nint count);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "nanosleep")]
    public static unsafe partial int Sleep(
        ThreadSleepTime* time,
        ThreadSleepTime* remaining);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "creat")]
    public static unsafe partial int CreateFile(
        byte* path,
        int mode);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "__wasilibc_open_nomode")]
    public static unsafe partial int OpenFile(
        byte* path,
        int flags);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "lseek")]
    public static safe partial long SeekFile(
        int descriptor,
        long offset,
        int whence);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    public static safe partial int CloseFile(int descriptor);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "fsync")]
    public static safe partial int FlushFile(int descriptor);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "rename")]
    public static unsafe partial int MoveFile(byte* path, byte* newPath);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "unlink")]
    public static unsafe partial int DeleteFile(byte* path);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "mkdir")]
    public static unsafe partial int CreateDirectory(
        byte* path,
        int mode);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "opendir")]
    public static unsafe partial nint OpenDirectory(byte* path);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "closedir")]
    public static safe partial int CloseDirectory(nint directory);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "openWindow")]
    public static unsafe partial void OpenWindow(
        byte* title,
        int titleLength,
        int width,
        int height);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "closeWindow")]
    public static safe partial void CloseWindow();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "takeWindowSize")]
    public static safe partial long TakeWindowSize();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "isWindowVisible")]
    public static safe partial int IsWindowVisible();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "isWindowFocused")]
    public static safe partial int IsWindowFocused();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "isOnMac")]
    public static safe partial int IsOnMac();

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "readGamepads")]
    public static unsafe partial void ReadGamepads(BrowserGamepad* gamepads, int count);

    [WasmImportLinkage]
    [LibraryImport(NativeLibraries.Page, EntryPoint = "takeInputEvent")]
    public static unsafe partial int TakeInputEvent(
        BrowserInputEvent* result,
        byte* code,
        int codeCapacity);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "__wasi_args_sizes_get")]
    public static unsafe partial ushort GetArgumentSizes(
        nuint* count,
        nuint* length);

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "__wasi_args_get")]
    public static unsafe partial ushort GetArguments(
        nint* arguments,
        byte* text);
}
