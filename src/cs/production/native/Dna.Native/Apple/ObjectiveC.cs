// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

internal static partial class ObjectiveC
{
    private const int LoadNow = 2;
    private const int LoadGlobal = 8;

    public static bool LoadFramework(ReadOnlySpan<byte> path)
    {
        fixed (byte* pathPointer = path)
        {
            unsafe
            {
                return OpenLibrary(pathPointer, LoadNow | LoadGlobal) != 0;
            }
        }
    }

    public static nint Class(ReadOnlySpan<byte> name)
    {
        fixed (byte* namePointer = name)
        {
            unsafe
            {
                return GetClass(namePointer);
            }
        }
    }

    public static nint Selector(ReadOnlySpan<byte> name)
    {
        fixed (byte* namePointer = name)
        {
            unsafe
            {
                return RegisterSelector(namePointer);
            }
        }
    }

    public static nint DefineClass(
        nint superclass,
        ReadOnlySpan<byte> name)
    {
        fixed (byte* namePointer = name)
        {
            unsafe
            {
                var existing = GetClass(namePointer);
                return existing != 0 ? existing : AllocateClassPair(superclass, namePointer, 0);
            }
        }
    }

    public static nint Protocol(ReadOnlySpan<byte> name)
    {
        fixed (byte* namePointer = name)
        {
            unsafe
            {
                return GetProtocol(namePointer);
            }
        }
    }

    public static void AddMethod(
        nint classPointer,
        nint selector,
        void* implementation,
        ReadOnlySpan<byte> types)
    {
        fixed (byte* typesPointer = types)
        {
            unsafe
            {
                _ = AddMethodToClass(classPointer, selector, implementation, typesPointer);
            }
        }
    }

    [LibraryImport(NativeLibraries.System, EntryPoint = "dlopen")]
    private static unsafe partial nint OpenLibrary(byte* path, int mode);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_getClass")]
    private static unsafe partial nint GetClass(byte* name);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_getProtocol")]
    private static unsafe partial nint GetProtocol(byte* name);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "class_addProtocol")]
    public static safe partial byte AddProtocol(nint classPointer, nint protocol);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "sel_registerName")]
    private static unsafe partial nint RegisterSelector(byte* name);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_allocateClassPair")]
    private static unsafe partial nint AllocateClassPair(
        nint superclass,
        byte* name,
        nuint extraBytes);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_registerClassPair")]
    public static safe partial void RegisterClass(nint classPointer);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "class_addMethod")]
    private static unsafe partial byte AddMethodToClass(
        nint classPointer,
        nint selector,
        void* implementation,
        byte* types);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_autoreleasePoolPush")]
    public static safe partial nint PushAutoreleasePool();

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_autoreleasePoolPop")]
    public static safe partial void PopAutoreleasePool(nint pool);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(nint receiver, nint selector);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2,
        nint argument3);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        CGRect rectangle);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial nint Send(
        nint receiver,
        nint selector,
        CGRect rectangle,
        nint argument0,
        nint argument1,
        nint argument2);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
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

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(nint receiver, nint selector);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1,
        nint argument2);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        double argument0);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial void SendVoid(
        nint receiver,
        nint selector,
        CGSize size);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial byte SendByte(nint receiver, nint selector);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial byte SendByte(
        nint receiver,
        nint selector,
        nint argument0);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial byte SendByte(
        nint receiver,
        nint selector,
        nint argument0,
        nint argument1);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial double SendDouble(nint receiver, nint selector);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial float SendFloat(nint receiver, nint selector);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial CGRect SendRectangle(nint receiver, nint selector);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    public static safe partial CGPoint SendPoint(nint receiver, nint selector);
}
