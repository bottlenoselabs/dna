// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Unix
{
    [LibraryImport(NativeLibraries.C, EntryPoint = "open")]
    public static unsafe partial int Open(
        byte* path,
        int flags);

    [LibraryImport(NativeLibraries.C, EntryPoint = "write")]
    public static unsafe partial nint Write(
        int descriptor,
        byte* buffer,
        nint count);

    [LibraryImport(NativeLibraries.C, EntryPoint = "close")]
    public static safe partial int Close(int descriptor);
}
