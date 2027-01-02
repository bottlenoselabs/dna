// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputNamesTests
{
    [Fact]
    public void WhenAKeyOrAButtonIsNamed_ThenItIsItsNameInCode()
    {
        foreach (var key in Enum.GetValues<Key>())
        {
            Assert.Equal(key.ToString(), Encoding.UTF8.GetString(InputNames.Get(key)));
        }

        foreach (var button in Enum.GetValues<MouseButton>())
        {
            Assert.Equal(button.ToString(), Encoding.UTF8.GetString(InputNames.Get(button)));
        }

        foreach (var button in Enum.GetValues<GamepadButton>())
        {
            Assert.Equal(button.ToString(), Encoding.UTF8.GetString(InputNames.Get(button)));
        }
    }

    [Fact]
    public void WhenANameIsLookedUp_ThenItsKeyOrButtonIsFound()
    {
        Assert.Equal(Key.Digit1, InputNames.FindKey("Digit1"u8));
        Assert.Equal(MouseButton.Forward, InputNames.FindMouseButton("Forward"u8));
        Assert.Equal(GamepadButton.RightTrigger, InputNames.FindGamepadButton("RightTrigger"u8));
        Assert.Equal(Key.None, InputNames.FindKey("digit1"u8));
    }
}
