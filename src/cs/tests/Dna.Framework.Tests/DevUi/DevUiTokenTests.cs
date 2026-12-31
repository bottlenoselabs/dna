// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class DevUiTokenTests
{
    [Fact]
    public void WhenTheColorsAreRead_ThenEachIsItsDesignToken()
    {
        DesignTokens.AssertAreColors(typeof(DevUiColors));
    }
}
