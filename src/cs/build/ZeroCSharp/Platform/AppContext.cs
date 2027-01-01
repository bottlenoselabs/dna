// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace System;

internal static class AppContext
{
    public static bool TryGetSwitch(
        ReadOnlySpan<char> switchName,
        out bool isEnabled)
    {
        isEnabled = false;
        return false;
    }
}
