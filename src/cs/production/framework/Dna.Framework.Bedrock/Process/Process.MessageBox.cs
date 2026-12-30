// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    public static bool HasMessageBox => TargetPlatform.IsMacOS || TargetPlatform.IsWindows;

    public static bool ShowMessageBox(
        ReadOnlySpan<byte> title,
        ReadOnlySpan<byte> text,
        bool isQuestion)
    {
        if (TargetPlatform.IsMacOS)
        {
            return ShowMessageBoxOnMacOS(title, text, isQuestion);
        }

        return TargetPlatform.IsWindows && ShowMessageBoxOnWindows(title, text, isQuestion);
    }
}
