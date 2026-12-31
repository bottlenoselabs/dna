// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputRecordingLimitsTests
{
    [Fact]
    public void WhenAnImageIsAsLargeAsItCanBe_ThenARecordingCanHaveItsSize()
    {
        Assert.Equal(GpuDevice.MaximumTextureSize, InputText.MaximumSide);
    }

    [Fact]
    public void WhenAMatchIsRecorded_ThenItsKeyAndVersionFillItsBytes()
    {
        Assert.Equal(MultiplayerRecording.KeyBytes + MultiplayerRules.VersionBytes, InputRecording.MatchBytes);
    }
}
