// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;

namespace bottlenoselabs.Dna.Native.Tests;

public sealed class WindowsAudioFormatTests
{
    [Fact]
    public void WhenTheFormatIsMeasured_ThenItHasNoSpaceAtItsEnd()
    {
        Assert.Equal(18, Unsafe.SizeOf<WindowsAudioFormat>());
    }
}
