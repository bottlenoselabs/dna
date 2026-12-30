// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static partial class LinuxThreadIds
{
    private const int LinkMaximumBytes = 64;

    public static ulong GetCurrent()
    {
        Span<byte> link = stackalloc byte[LinkMaximumBytes];
        int linkBytes;
        unsafe
        {
            fixed (byte* path = "/proc/thread-self\0"u8)
            fixed (byte* linkStart = link)
            {
                linkBytes = (int)ReadLink(path, linkStart, (nuint)link.Length);
            }
        }

        Assert.True(linkBytes > 0);
        var processTaskThread = link[..linkBytes];
        return ulong.Parse(processTaskThread[(processTaskThread.LastIndexOf((byte)'/') + 1)..], CultureInfo.InvariantCulture);
    }

    [LibraryImport("libc", EntryPoint = "readlink")]
    private static unsafe partial nint ReadLink(
        byte* path,
        byte* link,
        nuint linkBytes);
}
