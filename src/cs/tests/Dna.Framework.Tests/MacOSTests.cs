// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MacOSTests
{
    [Fact]
    public void TheMajorVersionIsTheOneDotNetSees()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Assert.Skip("The version is read from macOS.");
            return;
        }

        Assert.Equal(Environment.OSVersion.Version.Major, MacOS.GetMajorVersion());
    }
}
