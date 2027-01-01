// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    internal static void ReadGamepads()
    {
        if (TargetPlatform.IsWindows)
        {
            WindowsGamepads.Read(Window.IsFocused, Stopwatch.GetTimestamp());
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppleGamepads.Read(Window.IsFocused);
        }
    }
}
