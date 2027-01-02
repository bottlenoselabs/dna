// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private static DisplaySettings* _settings;

    public static bool IsFullScreen
    {
        get => Volatile.Read(ref Settings.IsFullScreen);
        set => Volatile.Write(ref Settings.IsFullScreen, value);
    }

    public static bool IsMouseKeptInWindow
    {
        get => Volatile.Read(ref Settings.IsMouseKeptInWindow);
        set => Volatile.Write(ref Settings.IsMouseKeptInWindow, value);
    }

    public static bool IsMouseHidden
    {
        get => Volatile.Read(ref Settings.IsMouseHidden);
        set => Volatile.Write(ref Settings.IsMouseHidden, value);
    }

    internal static bool CanBeFullScreen => !TargetPlatform.IsBrowser && !Settings.IsShownInStudio;

    internal static int FrameRate => Settings.FrameRate;

    internal static int FrameRateTarget
    {
        get => Settings.FrameRateTarget;
        set => Settings.FrameRateTarget = FrameRates.IsTarget(value) ? value : FrameRates.BestPerformance;
    }

    internal static ref DisplaySettings Settings
    {
        get
        {
            unsafe
            {
                if (_settings == null)
                {
                    _settings = Memory.GetSharedState<DisplaySettings>("DisplaySettings"u8, out _);
                }

                return ref *_settings;
            }
        }
    }
}
