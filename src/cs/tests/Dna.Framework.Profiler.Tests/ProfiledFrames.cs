// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class ProfiledFrames
{
    private static long _number;

    public static void MarkNext()
    {
        _number = Profiler.IsRecording ? _number + 1 : 1;
        Profiler.MarkFrame(_number);
    }
}
