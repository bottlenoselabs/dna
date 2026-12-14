// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct UnusedGame : IGame
{
    public static int RunCount { get; set; }

    public static int Run()
    {
        RunCount++;
        return 0;
    }
}
