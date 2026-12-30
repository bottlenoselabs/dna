// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class WindowsC
{
    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "signal")]
    public static unsafe partial nint SetSignalHandler(int signal, delegate* unmanaged<int, void> handler);
}
