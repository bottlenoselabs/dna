// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class ZeroCSharp
{
    [LibraryImport(NativeLibraries.ZeroCSharp, EntryPoint = "ZeroFiberInit")]
    public static unsafe partial nint CreateFiber(
        byte* top,
        byte* bottom,
        delegate* unmanaged<nint, void> function,
        nint argument);

    [LibraryImport(NativeLibraries.ZeroCSharp, EntryPoint = "ZeroFiberSwitch")]
    public static unsafe partial void SwitchFiber(
        nint* saved,
        nint resumed);
}
