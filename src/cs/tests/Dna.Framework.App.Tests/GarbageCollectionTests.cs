// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class GarbageCollectionTests
{
    [Fact]
    public void WhenTestsRun_ThenNoBackgroundCollectionIsCountedAsTheirGarbage()
    {
        Assert.Equal(GCLatencyMode.Batch, GCSettings.LatencyMode);
    }
}
