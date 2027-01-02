// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleMessageBox
{
    private const uint Utf8Encoding = 0x08000100;
    private const nuint StopAlertLevel = 0;
    private const nuint ResponseMask = 3;
    private const nuint DefaultResponse = 0;

    public static bool Show(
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
                CreateString(title),
                CreateString(text),
                CreateString(isQuestion ? "Yes"u8 : "OK"u8),
                isQuestion ? CreateString("No"u8) : 0,
                0,
                &response);
        }

        return isQuestion && error == 0 && (response & ResponseMask) == DefaultResponse;
    }

    private static nint CreateString(ReadOnlySpan<byte> utf8)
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
