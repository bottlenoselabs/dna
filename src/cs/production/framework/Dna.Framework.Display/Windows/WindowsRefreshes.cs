// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("windows")]
internal static class WindowsRefreshes
{
    private const uint OnlyFromSystemFolder = 0x0800;
    private const int LibraryNameCapacity = 16;

    private static delegate* unmanaged<nint, Win32DisplayTiming*, int> _getTiming;
    private static delegate* unmanaged<int> _waitForRefresh;

    public static void Initialize()
    {
        Span<char> name = stackalloc char[LibraryNameCapacity];
        name.Clear();
        _ = Utf16.Write("dwmapi.dll"u8, name[..^1], out _);
        fixed (char* namePointer = name)
        fixed (byte* getTiming = "DwmGetCompositionTimingInfo\0"u8)
        fixed (byte* waitForRefresh = "DwmFlush\0"u8)
        {
            unsafe
            {
                var library = Kernel32.OpenLibrary(namePointer, 0, OnlyFromSystemFolder);
                if (library == 0)
                {
                    return;
                }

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
