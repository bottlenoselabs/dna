// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsRefreshes
{
    private static delegate* unmanaged<nint, Win32DisplayTiming*, int> _getTiming;
    private static delegate* unmanaged<int> _waitForRefresh;

    public static void Initialize()
    {
        var library = WindowsLibraries.Open("dwmapi.dll"u8);
        if (library == 0)
        {
            return;
        }

        fixed (byte* getTiming = "DwmGetCompositionTimingInfo\0"u8)
        fixed (byte* waitForRefresh = "DwmFlush\0"u8)
        {
            unsafe
            {
                _getTiming = (delegate* unmanaged<nint, Win32DisplayTiming*, int>)Kernel32.FindFunction(library, getTiming);
                _waitForRefresh = (delegate* unmanaged<int>)Kernel32.FindFunction(library, waitForRefresh);
            }
        }
    }

    public static int ReadFrameRate()
    {
        if (_getTiming == null || _waitForRefresh == null)
        {
            return 0;
        }

        var timing = new Win32DisplayTiming { Size = Win32DisplayTiming.SizeBytes };
        int result;
        unsafe
        {
            result = _getTiming(0, &timing);
        }

        return result < 0 || timing.RefreshRateDenominator == 0 ? 0 : (int)(timing.RefreshRateNumerator / timing.RefreshRateDenominator);
    }

    public static void Wait(in FramePacing pacing, long lastFrameTimestamp)
    {
        var refreshCount = 0;
        while (pacing.IsRefreshNeeded(refreshCount, Stopwatch.GetElapsedTime(lastFrameTimestamp)) && WaitForOne())
        {
            refreshCount++;
        }
    }

    public static bool WaitForOne()
    {
        unsafe
        {
            return _waitForRefresh != null && _waitForRefresh() >= 0;
        }
    }
}
