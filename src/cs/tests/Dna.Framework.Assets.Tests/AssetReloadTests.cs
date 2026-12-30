// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class AssetReloadTests
{
    [Fact]
    public void WhenMoreReloadsAreNotedThanAreKept_ThenTheLastOnesAreKept()
    {
        var first = Assets.ReloadCount + 1;

        Span<byte> path = stackalloc byte[1];
        for (var i = 0; i <= Assets.MaximumReloadCount; i++)
        {
            path[0] = (byte)('a' + i);
            Assets.NoteReload(path);
        }

        var last = first + Assets.MaximumReloadCount;
        Assert.Equal(last, Assets.ReloadCount);
        Assert.False(Assets.TryGetReload(first, out _));
        Assert.True(Assets.TryGetReload(first + 1, out var kept));
        Assert.Equal(Utf8.GetHashIgnoringCase("B"u8), kept.PathHash);
        Assert.True(Assets.TryGetReload(last, out _));
        Assert.False(Assets.TryGetReload(last + 1, out _));
    }
}
