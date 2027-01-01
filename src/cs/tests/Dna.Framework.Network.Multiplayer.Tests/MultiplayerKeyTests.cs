// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MultiplayerKeyTests
{
    [Fact]
    public void WhenSixteenBytesAreHashed_ThenTheHashIsSipHashs()
    {
        var key = new MultiplayerKey
        {
            First = 0x0706050403020100,
            Second = 0x0F0E0D0C0B0A0908
        };

        var hash = key.GetHash(0x0706050403020100, 0x0F0E0D0C0B0A0908);

        Assert.Equal(0x3F2ACC7F57C29BDBul, hash);
    }

    [Fact]
    public void WhenTwoKeysAreCreated_ThenTheyDiffer()
    {
        var isFirstCreated = MultiplayerKey.TryCreate(out var first);
        var isSecondCreated = MultiplayerKey.TryCreate(out var second);

        Assert.True(isFirstCreated && isSecondCreated);
        Assert.NotEqual(first.First, second.First);
        Assert.NotEqual(first.Second, second.Second);
    }
}
