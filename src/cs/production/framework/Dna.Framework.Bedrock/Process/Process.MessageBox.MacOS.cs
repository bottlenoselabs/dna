// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const uint Utf8Encoding = 0x08000100;
    private const nuint StopAlertLevel = 0;
    private const nuint ResponseMask = 3;
    private const nuint DefaultResponse = 0;

    [SupportedOSPlatform("macos")]
    private static bool ShowMessageBoxOnMacOS(
        ReadOnlySpan<byte> title,
        ReadOnlySpan<byte> text,
        bool isQuestion)
    {
        nuint response = 0;
        int error;
        unsafe
        {
            error = MacOS.ShowAlert(
                0,
                StopAlertLevel,
                0,
                0,
                0,
                CreateStringOnMacOS(title),
                CreateStringOnMacOS(text),
                CreateStringOnMacOS(isQuestion ? "Yes"u8 : "OK"u8),
                isQuestion ? CreateStringOnMacOS("No"u8) : 0,
                0,
                &response);
        }

        return isQuestion && error == 0 && (response & ResponseMask) == DefaultResponse;
    }

    [SupportedOSPlatform("macos")]
    private static nint CreateStringOnMacOS(ReadOnlySpan<byte> utf8)
    {
        fixed (byte* start = utf8)
        {
            unsafe
            {
                return MacOS.CreateString(0, start, utf8.Length, Utf8Encoding, 0);
            }
        }
    }
}
