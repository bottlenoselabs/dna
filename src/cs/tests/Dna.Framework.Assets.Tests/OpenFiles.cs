// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

internal static partial class OpenFiles
{
    private const nint CurrentProcess = -1;

    public static int Count()
    {
        if (TargetPlatform.IsWindows)
        {
            return CountHandles();
        }

        var names = new byte[64 * 1024];
        var listed = File.ListFiles(FileFolder.System, "/dev/fd"u8, names);
        Assert.False(listed.IsError);
        var count = names.AsSpan(0, listed.Value).Count((byte)0);
        Assert.NotEqual(0, count);
        return count;
    }

    [SupportedOSPlatform("windows")]
    private static int CountHandles()
    {
        uint count;
        unsafe
        {
            Assert.NotEqual(0, GetProcessHandleCount(CurrentProcess, &count));
        }

        return (int)count;
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport("kernel32.dll")]
    private static unsafe partial int GetProcessHandleCount(nint process, uint* count);
}
