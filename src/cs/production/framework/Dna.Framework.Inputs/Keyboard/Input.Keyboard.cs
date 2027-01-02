// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Input
{
    public static KeyboardKind KeyboardKind => TargetPlatform.IsMacOS || IsBrowserOnMac ? KeyboardKind.Mac : KeyboardKind.Windows;

    internal static bool IsBrowserOnMac { get; set; }
}
