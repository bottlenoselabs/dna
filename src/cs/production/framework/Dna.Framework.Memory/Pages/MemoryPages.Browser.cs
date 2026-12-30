// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class MemoryPages
{
    [SupportedOSPlatform("browser")]
    private static byte* ReserveInBrowser(nuint sizeBytes)
    {
        unsafe
        {
            var address = (byte*)NativeMemory.Alloc(sizeBytes + MemoryStackState.SizeBytes);
            return address == null ? null : MemoryAllocatorFunctions.AlignUp(address, MemoryStackState.SizeBytes);
        }
    }
}
