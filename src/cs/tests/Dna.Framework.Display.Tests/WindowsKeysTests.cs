// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class WindowsKeysTests
{
    [Theory]
    [InlineData(0x1E, false, Key.A)]
    [InlineData(0x29, false, Key.Grave)]
    [InlineData(0x56, false, Key.IsoBackslash)]
    [InlineData(0x1D, false, Key.LeftControl)]
    [InlineData(0x1D, true, Key.RightControl)]
    [InlineData(0x38, false, Key.LeftAlt)]
    [InlineData(0x38, true, Key.RightAlt)]
    [InlineData(0x1C, false, Key.Enter)]
    [InlineData(0x1C, true, Key.KeypadEnter)]
    [InlineData(0x48, false, Key.Keypad8)]
    [InlineData(0x48, true, Key.UpArrow)]
    [InlineData(0x45, true, Key.NumLock)]
    [InlineData(0x45, false, Key.None)]
    [InlineData(0x5B, true, Key.LeftSuper)]
    public void WhenAScanCodeIsTurnedIntoAKey_ThenItIsTheKeyInThatPlace(
        int scanCode,
        bool isExtended,
        Key key)
    {
        Assert.Equal(key, WindowsKeys.ToKey(scanCode, isExtended));
    }

    [Fact]
    public void WhenEveryScanCodeIsTurnedIntoAKey_ThenNoKeyIsMissing()
    {
        var keys = new List<Key>();
        for (var scanCode = 0; scanCode < 256; scanCode++)
        {
            keys.Add(WindowsKeys.ToKey(scanCode, false));
            keys.Add(WindowsKeys.ToKey(scanCode, true));
        }

        var missing = Enum.GetValues<Key>().Where(key => key != Key.None && !keys.Contains(key));

        Assert.Empty(missing);
    }
}
