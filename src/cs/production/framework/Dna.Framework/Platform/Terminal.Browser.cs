// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Terminal
{
    private const int StandardErrorInBrowser = 2;

    [SupportedOSPlatform("browser")]
    private static void WriteInBrowser(ReadOnlySpan<byte> utf8)
    {
        _ = Browser.Write(StandardErrorInBrowser, utf8);
    }
}
