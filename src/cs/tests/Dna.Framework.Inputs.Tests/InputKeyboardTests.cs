// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputKeyboardTests
{
    [Fact]
    public void WhenTheKeyboardsKindIsAsked_ThenItIsTheComputers()
    {
        var expected = TargetPlatform.IsMacOS ? KeyboardKind.Mac : KeyboardKind.Windows;

        Assert.Equal(expected, Input.KeyboardKind);
    }

    [Fact]
    public void GivenABrowserOnAMac_WhenTheKeyboardsKindIsAsked_ThenItIsAMacs()
    {
        Input.IsBrowserOnMac = true;

        var kind = Input.KeyboardKind;

        Input.IsBrowserOnMac = false;
        Assert.Equal(KeyboardKind.Mac, kind);
    }
}
