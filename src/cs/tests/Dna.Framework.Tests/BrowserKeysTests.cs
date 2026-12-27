// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class BrowserKeysTests
{
    [Theory]
    [InlineData("KeyA", Key.A)]
    [InlineData("KeyZ", Key.Z)]
    [InlineData("Digit0", Key.Digit0)]
    [InlineData("Digit9", Key.Digit9)]
    [InlineData("F1", Key.F1)]
    [InlineData("F12", Key.F12)]
    [InlineData("Escape", Key.Escape)]
    [InlineData("Tab", Key.Tab)]
    [InlineData("CapsLock", Key.CapsLock)]
    [InlineData("Space", Key.Space)]
    [InlineData("Enter", Key.Enter)]
    [InlineData("Backspace", Key.Backspace)]
    [InlineData("Insert", Key.Insert)]
    [InlineData("Delete", Key.Delete)]
    [InlineData("Home", Key.Home)]
    [InlineData("End", Key.End)]
    [InlineData("PageUp", Key.PageUp)]
    [InlineData("PageDown", Key.PageDown)]
    [InlineData("ArrowLeft", Key.LeftArrow)]
    [InlineData("ArrowRight", Key.RightArrow)]
    [InlineData("ArrowUp", Key.UpArrow)]
    [InlineData("ArrowDown", Key.DownArrow)]
    [InlineData("Minus", Key.Minus)]
    [InlineData("Equal", Key.Equal)]
    [InlineData("BracketLeft", Key.LeftBracket)]
    [InlineData("BracketRight", Key.RightBracket)]
    [InlineData("Backslash", Key.Backslash)]
    [InlineData("Semicolon", Key.Semicolon)]
    [InlineData("Quote", Key.Apostrophe)]
    [InlineData("Backquote", Key.Grave)]
    [InlineData("Comma", Key.Comma)]
    [InlineData("Period", Key.Period)]
    [InlineData("Slash", Key.Slash)]
    [InlineData("IntlBackslash", Key.IsoBackslash)]
    [InlineData("ShiftLeft", Key.LeftShift)]
    [InlineData("ShiftRight", Key.RightShift)]
    [InlineData("ControlLeft", Key.LeftControl)]
    [InlineData("ControlRight", Key.RightControl)]
    [InlineData("AltLeft", Key.LeftAlt)]
    [InlineData("AltRight", Key.RightAlt)]
    [InlineData("MetaLeft", Key.LeftSuper)]
    [InlineData("MetaRight", Key.RightSuper)]
    [InlineData("Numpad0", Key.Keypad0)]
    [InlineData("Numpad9", Key.Keypad9)]
    [InlineData("NumpadDecimal", Key.KeypadDecimal)]
    [InlineData("NumpadAdd", Key.KeypadAdd)]
    [InlineData("NumpadSubtract", Key.KeypadSubtract)]
    [InlineData("NumpadMultiply", Key.KeypadMultiply)]
    [InlineData("NumpadDivide", Key.KeypadDivide)]
    [InlineData("NumpadEnter", Key.KeypadEnter)]
    [InlineData("NumpadEqual", Key.KeypadEqual)]
    [InlineData("NumLock", Key.NumLock)]
    [InlineData("ContextMenu", Key.Menu)]
    [InlineData("Key", Key.None)]
    [InlineData("MediaPlayPause", Key.None)]
    [InlineData("", Key.None)]
    public void WhenACodeIsTurnedIntoAKey_ThenItIsTheKeyInThatPlace(string code, Key key)
    {
        Assert.Equal(key, BrowserKeys.ToKey(Encoding.UTF8.GetBytes(code)));
    }
}
