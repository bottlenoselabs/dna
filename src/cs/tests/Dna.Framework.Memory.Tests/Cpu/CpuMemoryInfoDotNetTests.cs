// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class CpuMemoryInfoDotNetTests
{
    [Fact]
    public void WhenThePageSizeIsRead_ThenItIsWhatDotNetSays()
    {
        Assert.Equal(Environment.SystemPageSize, CpuMemoryInfo.Current.PageSize);
    }
}
