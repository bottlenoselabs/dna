// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class MemoryPages
{
    public static byte* Reserve(nuint sizeBytes)
    {
        if (TargetPlatform.IsWindows)
        {
            return ReserveOnWindows(sizeBytes);
        }
        else if (TargetPlatform.IsUnix)
        {
            return ReserveOnUnix(sizeBytes);
        }
        else if (TargetPlatform.IsBrowser)
        {
            return ReserveInBrowser(sizeBytes);
        }

        return null;
    }

    public static bool Commit(byte* address, nuint sizeBytes)
    {
        if (TargetPlatform.IsWindows)
        {
            return CommitOnWindows(address, sizeBytes);
        }
        else if (TargetPlatform.IsUnix)
        {
            return CommitOnUnix(address, sizeBytes);
        }

        return TargetPlatform.IsBrowser;
    }

    public static bool CommitGuard(byte* address, nuint sizeBytes)
    {
        return TargetPlatform.IsWindows && CommitGuardOnWindows(address, sizeBytes);
    }

    public static bool Decommit(
        byte* address,
        nuint sizeBytes,
        bool staysReadable)
    {
        if (TargetPlatform.IsWindows)
        {
            return DecommitOnWindows(address, sizeBytes, staysReadable);
        }
        else if (TargetPlatform.IsUnix)
        {
            return DecommitOnUnix(address, sizeBytes, staysReadable);
        }

        return TargetPlatform.IsBrowser;
    }

    public static void Release(byte* address, nuint sizeBytes)
    {
        if (TargetPlatform.IsWindows)
        {
            ReleaseOnWindows(address);
        }
        else if (TargetPlatform.IsUnix)
        {
            ReleaseOnUnix(address, sizeBytes);
        }
    }
}
