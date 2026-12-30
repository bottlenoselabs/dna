// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Bcrypt
{
    public const uint UseSystemRandomFlag = 2;

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Bcrypt, EntryPoint = "BCryptGenRandom")]
    public static unsafe partial int GetRandom(
        nint algorithm,
        byte* destination,
        uint destinationSize,
        uint flags);
}
