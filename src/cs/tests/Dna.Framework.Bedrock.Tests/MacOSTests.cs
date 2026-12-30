// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MacOSTests
{
    [Fact]
    public void GivenMacOS_WhenItsMajorVersionIsRead_ThenItIs27OrLater()
    {
        if (!TargetPlatform.IsMacOS)
        {
            Assert.Skip("The version is read from macOS.");
            return;
        }

        Assert.InRange(MacOS.GetMajorVersion(), 27, 99);
    }
}
