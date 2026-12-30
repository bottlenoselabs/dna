// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int SpareStackBytesOnMacOS = 64 * 1024;

    private static int _isCrashing;
    private static nint _fiberStacks;
    private static nuint _fiberStacksBytes;

    public static int SpareStackBytes => TargetPlatform.IsZeroCSharp && TargetPlatform.IsMacOS ? SpareStackBytesOnMacOS : 0;

    public static int KeptStackBytes => TargetPlatform.IsZeroCSharp && TargetPlatform.IsWindows ? KeptStackBytesOnWindows : 0;

    private static ReadOnlySpan<byte> EndedItself => "The game crashed: it ended itself because of an error, such as an index that's out of range."u8;

    public static void CatchCrashes()
    {
        if (!TargetPlatform.IsZeroCSharp)
        {
            return;
        }

        FindProgram();
        if (TargetPlatform.IsMacOS)
        {
            CatchCrashesOnMacOS();
        }
        else if (TargetPlatform.IsWindows)
        {
            CatchCrashesOnWindows();
        }
    }

    public static void KeepStackForACrash(Span<byte> spareStack)
    {
        if (!TargetPlatform.IsZeroCSharp)
        {
            return;
        }

        if (TargetPlatform.IsMacOS)
        {
            KeepStackForACrashOnMacOS(spareStack);
        }
        else if (TargetPlatform.IsWindows)
        {
            KeepStackForACrashOnWindows();
        }
    }

    public static void SetFiberStacks(nint start, nuint sizeBytes)
    {
        _fiberStacks = start;
        _fiberStacksBytes = sizeBytes;
    }

    private static bool IsFirstCrash()
    {
        return Interlocked.Exchange(ref _isCrashing, 1) == 0;
    }

    private static void RunAfterCrash()
    {
        var afterCrash = AfterCrash;
        if (afterCrash != null)
        {
            unsafe
            {
                afterCrash();
            }
        }
    }
}
