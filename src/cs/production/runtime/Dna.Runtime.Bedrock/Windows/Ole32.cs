// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Ole32
{
    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ole32, EntryPoint = "CoInitializeEx")]
    public static safe partial int Start(nint reserved, uint options);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ole32, EntryPoint = "CoUninitialize")]
    public static safe partial void Stop();

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ole32, EntryPoint = "CoCreateInstance")]
    public static unsafe partial int Create(
        Guid* classId,
        nint outer,
        uint context,
        Guid* interfaceId,
        nint* instance);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ole32, EntryPoint = "CoTaskMemFree")]
    public static safe partial void Free(nint memory);
}
