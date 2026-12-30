// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int MaximumMessageBoxLength = 2048;
    private const uint YesNoButtons = 0x4;
    private const uint ErrorIcon = 0x10;
    private const uint InForeground = 0x10000;
    private const uint OnTop = 0x40000;
    private const int YesResponse = 6;

    [SupportedOSPlatform("windows")]
    private static bool ShowMessageBoxOnWindows(
        ReadOnlySpan<byte> title,
        ReadOnlySpan<byte> text,
        bool isQuestion)
    {
        Span<char> titleText = stackalloc char[MaximumMessageBoxLength];
        Span<char> boxText = stackalloc char[MaximumMessageBoxLength];
        titleText[Utf16.Write(title, titleText[..^1], out _)] = '\0';
        boxText[Utf16.Write(text, boxText[..^1], out _)] = '\0';
        fixed (char* titleStart = titleText)
        fixed (char* textStart = boxText)
        {
            unsafe
            {
                var options = ErrorIcon | InForeground | OnTop | (isQuestion ? YesNoButtons : 0);
                return User32.ShowMessageBox(0, textStart, titleStart, options) == YesResponse;
            }
        }
    }
}
