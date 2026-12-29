// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal sealed class MultiplayerTestNumbers
{
    private ulong _last = 1;

    public int Next(int minimum, int end)
    {
        return minimum + (int)(NextShare() * (end - minimum));
    }

    public double NextShare()
    {
        _last = GameStateHash.Add(_last, 1);
        return (_last >> 11) / (double)(1ul << 53);
    }
}
