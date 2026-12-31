// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    internal static bool HasMessageBox => TargetPlatform.IsMacOS || TargetPlatform.IsWindows;

    internal static bool ShowMessageBox(
        ReadOnlySpan<byte> title,
        ReadOnlySpan<byte> text,
        bool isQuestion)
    {
        if (TargetPlatform.IsMacOS)
        {
            return AppleMessageBox.Show(title, text, isQuestion);
        }

        return TargetPlatform.IsWindows && WindowsMessageBox.Show(title, text, isQuestion);
    }
}
