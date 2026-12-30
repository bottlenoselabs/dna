// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class DisplayTests
{
    [Fact]
    public void GivenNoInput_WhenTheDisplayIsInitialized_ThenItIsAnError()
    {
        Input.Shutdown();

        var result = Display.Initialize(default);

        Assert.Equal(ErrorCode.NotInitialized, result.Error.Code);
    }
}
