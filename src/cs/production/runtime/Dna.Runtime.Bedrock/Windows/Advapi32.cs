// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Advapi32
{
    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Advapi32, EntryPoint = "RegGetValueW")]
    public static unsafe partial int ReadRegistryValue(
        nint key,
        char* subKey,
        char* valueName,
        uint flags,
        uint* type,
        void* data,
        uint* dataSize);
}
