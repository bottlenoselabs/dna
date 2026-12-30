// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private static int _changeCount;

    internal static int ChangeCount => Volatile.Read(ref _changeCount);

    internal static void AddChange()
    {
        _ = Interlocked.Increment(ref _changeCount);
        unsafe
        {
            ThreadSignal.WakeAll((int*)Unsafe.AsPointer(ref _changeCount));
        }
    }

    internal static void WaitForChange(int lastChangeCount, TimeSpan longest)
    {
        if (TargetPlatform.IsMacOS)
        {
            unsafe
            {
                ThreadSignal.WaitOnMacOS((int*)Unsafe.AsPointer(ref _changeCount), lastChangeCount, longest);
            }
        }
    }
}
