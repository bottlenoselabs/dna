// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    [SupportedOSPlatform("browser")]
    private static void WriteStandardErrorInBrowser(ReadOnlySpan<byte> utf8)
    {
        _ = Browser.WriteDescriptor(StandardErrorDescriptor, utf8);
    }
}
