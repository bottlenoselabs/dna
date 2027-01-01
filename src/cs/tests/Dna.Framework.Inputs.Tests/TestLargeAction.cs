// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal enum TestLargeAction : long
{
    None,
    Jump,
    Last = 15,
    TooLarge = 1L << 32
}
