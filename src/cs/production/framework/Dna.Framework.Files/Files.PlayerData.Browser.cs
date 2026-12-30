// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    [SupportedOSPlatform("browser")]
    private static int WritePlayerDataDirectoryInBrowser(ReadOnlySpan<byte> id, Span<byte> destination)
    {
        return WriteDirectory(default, "player-data:/"u8, id, destination);
    }
}
