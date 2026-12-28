// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class GameStateHashTests
{
    [Fact]
    public void WhenAnyByteDiffers_ThenTheHashDiffers()
    {
        var bytes = new byte[(11 * sizeof(ulong)) + 3];
        var hashes = new HashSet<ulong> { GameStateHash.Add(GameStateHash.Empty, bytes) };

        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = 1;
            _ = hashes.Add(GameStateHash.Add(GameStateHash.Empty, bytes));
            bytes[i] = 0;
        }

        Assert.Equal(bytes.Length + 1, hashes.Count);
    }
}
