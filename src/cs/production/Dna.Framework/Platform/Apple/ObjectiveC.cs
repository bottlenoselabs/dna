// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class ObjectiveC
{
    private const string RuntimeLibrary = "/usr/lib/libobjc.A.dylib";
    private const string SystemLibrary = "/usr/lib/libSystem.B.dylib";
    private const int LoadNow = 2;
    private const int LoadGlobal = 8;

    public static bool LoadFramework(ReadOnlySpan<byte> path)
    {
        unsafe
        {
            fixed (byte* pathPointer = path)
            {
                return OpenLibrary(pathPointer, LoadNow | LoadGlobal) != 0;
            }
        }
    }

    public static nint Class(ReadOnlySpan<byte> name)
    {
        unsafe
        {
            fixed (byte* namePointer = name)
            {
                return GetClass(namePointer);
            }
        }
    }

    public static nint Selector(ReadOnlySpan<byte> name)
    {
        unsafe
        {
            fixed (byte* namePointer = name)
            {
                return RegisterSelector(namePointer);
            }
        }
    }

    public static nint DefineClass(
        nint superclass,
        ReadOnlySpan<byte> name)
    {
        unsafe
        {
            fixed (byte* namePointer = name)
            {
                var existing = GetClass(namePointer);
                return existing != 0 ? existing : AllocateClassPair(superclass, namePointer, 0);
            }
        }
    }

    public static void AddMethod(
        nint classPointer,
        nint selector,
        void* implementation,
        ReadOnlySpan<byte> types)
    {
        unsafe
        {
            fixed (byte* typesPointer = types)
            {
                _ = AddMethodToClass(classPointer, selector, implementation, typesPointer);
            }
        }
    }

    [LibraryImport(SystemLibrary, EntryPoint = "dlopen")]
    private static unsafe partial nint OpenLibrary(byte* path, int mode);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_getClass")]
    private static unsafe partial nint GetClass(byte* name);

    [LibraryImport(RuntimeLibrary, EntryPoint = "sel_registerName")]
    private static unsafe partial nint RegisterSelector(byte* name);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_allocateClassPair")]
    private static unsafe partial nint AllocateClassPair(
        nint superclass,
        byte* name,
        nuint extraBytes);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_registerClassPair")]
    public static safe partial void RegisterClass(nint classPointer);

    [LibraryImport(RuntimeLibrary, EntryPoint = "class_addMethod")]
    private static unsafe partial byte AddMethodToClass(
        nint classPointer,
        nint selector,
        void* implementation,
        byte* types);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_autoreleasePoolPush")]
    public static safe partial nint PushAutoreleasePool();

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_autoreleasePoolPop")]
    public static safe partial void PopAutoreleasePool(nint pool);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(nint receiver, nint selector);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2,
        nint argument3);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        CGRect rectangle,
        nint argument0,
        nint argument1,
        nint argument2);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint type,
        CGPoint location,
        nint modifierFlags,
        double timestamp,
        nint windowNumber,
        nint context,
        short subtype,
        nint data1,
        nint data2);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(nint receiver, nint selector);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        double argument0);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        CGSize size);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial byte SendByte(nint receiver, nint selector);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial byte SendByte(
        nint receiver,
        nint selector,
        nint argument0);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial byte SendByte(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial double SendDouble(nint receiver, nint selector);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial CGRect SendRectangle(nint receiver, nint selector);

    [LibraryImport(RuntimeLibrary, EntryPoint = "objc_msgSend")]
    public static safe partial CGPoint SendPoint(nint receiver, nint selector);
}
