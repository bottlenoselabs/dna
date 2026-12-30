// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputButtonsTests
{
    [Fact]
    public void WhenAButtonIsHeldAndReleased_ThenNoOtherIsHeld()
    {
        var buttons = default(InputButtons);

        for (var i = 0; i < InputButtons.Count; i++)
        {
            buttons.Hold(i);
            Assert.True(buttons.IsHeld(i));
            Assert.Equal(1, buttons.HeldCount);
            for (var other = 0; other < InputButtons.Count; other++)
            {
                Assert.Equal(other == i, buttons.IsHeld(other));
            }

            buttons.Release(i);
            Assert.Equal(0, buttons.HeldCount);
        }
    }

    [Fact]
    public void WhenButtonsAcrossTheWholeRangeAreHeldAndReleased_ThenTheHeldOnesAreCounted()
    {
        var buttons = default(InputButtons);

        buttons.Hold(0);
        buttons.Hold(63);
        buttons.Hold(64);
        buttons.Hold(127);
        buttons.Hold(127);

        Assert.Equal(4, buttons.HeldCount);
        buttons.Release(63);
        Assert.Equal(3, buttons.HeldCount);
        Assert.False(buttons.IsHeld(63));
        Assert.True(buttons.IsHeld(64));
    }
}
