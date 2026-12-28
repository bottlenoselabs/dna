// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed unsafe class AudioOutputTests
{
    [Fact]
    [SupportedOSPlatform("windows")]
    public void GivenWindows_WhenTheOutputIsOpened_ThenItHasADeviceOrWaitsForOne()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows opens a device while it plays.");
        var output = default(AudioOutput);
        Assert.False(output.Create().IsError);
        Assert.False(output.Open().IsError);

        var hasBuffer = output.TryGetBuffer(out var buffer);

        Assert.Equal(output.HasDevice, hasBuffer);
        Assert.Equal(hasBuffer ? AudioOutput.BufferLength : 0, buffer.Length);
        buffer.Clear();
        Assert.True(!hasBuffer || !output.Send().IsError);
        output.Close();
        output.Destroy();
    }

    [Fact]
    public void WhenTheFormatForWindowsIsMeasured_ThenItHasNoSpaceAtItsEnd()
    {
        Assert.Equal(18, sizeof(WindowsAudioFormat));
    }
}
