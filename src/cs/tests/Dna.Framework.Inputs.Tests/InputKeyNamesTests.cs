// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class InputKeyNamesTests : IDisposable
{
    private const string UsLetters = "abcdefghijklmnopqrstuvwxyz";
    private const string FrenchLetters = "qbcdefghijkl,noparstuvzxyw";
    private const string GreekLetters = "αβψδεφγηιξκλμνοπ;ρστθωςχυζ";

    public InputKeyNamesTests()
    {
        Assert.False(Input.Initialize().IsError);
    }

    public void Dispose()
    {
        Input.Shutdown();
    }

    [Theory]
    [InlineData(Key.Q, "A")]
    [InlineData(Key.A, "Q")]
    [InlineData(Key.W, "Z")]
    [InlineData(Key.M, ",")]
    [InlineData(Key.Semicolon, "M")]
    [InlineData(Key.Apostrophe, "Ù")]
    [InlineData(Key.Digit1, "1")]
    [InlineData(Key.Space, "Space")]
    [InlineData(Key.Escape, "Esc")]
    public void GivenAFrenchLayout_WhenAKeyIsNamed_ThenItIsWhatIsPrintedOnIt(Key key, string name)
    {
        var characters = CreateLayout(FrenchLetters);
        characters[(int)Key.Semicolon] = 'm';
        characters[(int)Key.Apostrophe] = 'ù';
        characters[(int)Key.Digit1] = '&';
        Input.SetKeyCharacters(characters);

        var printed = GetName(key);

        Assert.Equal(name, printed);
    }

    [Fact]
    public void GivenALayoutWithoutLatinLetters_WhenAKeyIsNamed_ThenItIsItsNameOnAUsKeyboard()
    {
        var characters = CreateLayout(GreekLetters);
        characters[(int)Key.Apostrophe] = '΄';
        characters[(int)Key.Semicolon] = '#';
        Input.SetKeyCharacters(characters);

        string[] names = [GetName(Key.A), GetName(Key.Q), GetName(Key.Apostrophe), GetName(Key.Semicolon)];

        Assert.Equal(["A", "Q", "'", ";"], names);
    }

    [Fact]
    public void GivenAHungarianLayout_WhenTheDigitsAreNamed_ThenOnlyOneKeyIsZero()
    {
        var characters = CreateLayout(UsLetters);
        characters[(int)Key.Grave] = '0';
        characters[(int)Key.Digit0] = 'ö';
        characters[(int)Key.Digit1] = '1';
        Input.SetKeyCharacters(characters);

        string[] names = [GetName(Key.Grave), GetName(Key.Digit0), GetName(Key.Digit1), GetName(Key.Digit2)];

        Assert.Equal(["0", "Ö", "1", "2"], names);
    }

    [Fact]
    public void GivenALayoutWithTheLastDigitOnALetter_WhenTheDigitsKeyIsNamed_ThenItIsWhatIsPrintedOnIt()
    {
        var characters = CreateLayout(UsLetters);
        characters[(int)Key.Q] = '9';
        characters[(int)Key.Digit9] = 'q';
        Input.SetKeyCharacters(characters);

        string[] names = [GetName(Key.Q), GetName(Key.Digit9)];

        Assert.Equal(["9", "Q"], names);
    }

    [Fact]
    public void GivenARomanianLayout_WhenItsLettersAreNamed_ThenTheyAreCapitals()
    {
        var characters = CreateLayout(UsLetters);
        characters[(int)Key.Semicolon] = 'ș';
        characters[(int)Key.Apostrophe] = 'ț';
        Input.SetKeyCharacters(characters);

        string[] names = [GetName(Key.Semicolon), GetName(Key.Apostrophe)];

        Assert.Equal(["Ş", "Ţ"], names);
    }

    [Fact]
    public void GivenATurkishLayout_WhenTheKeysOfBothLettersIAreNamed_ThenOneHasItsDot()
    {
        var characters = CreateLayout("abcdefghıjklmnopqrstuvwxyz");
        characters[(int)Key.Apostrophe] = 'i';
        Input.SetKeyCharacters(characters);

        string[] names = [GetName(Key.I), GetName(Key.Apostrophe)];

        Assert.Equal(["I", "İ"], names);
    }

    [Theory]
    [InlineData('\0')]
    [InlineData(' ')]
    [InlineData('\u00AD')]
    [InlineData('ơ')]
    [InlineData('€')]
    public void GivenACharacterWithoutAName_WhenItsKeyIsNamed_ThenItIsItsNameOnAUsKeyboard(char character)
    {
        var characters = CreateLayout(UsLetters);
        characters[(int)Key.LeftBracket] = character;
        Input.SetKeyCharacters(characters);

        var name = GetName(Key.LeftBracket);

        Assert.Equal("[", name);
    }

    [Theory]
    [InlineData('<', "<")]
    [InlineData('\\', "Key by left Shift")]
    public void GivenAKeyByLeftShift_WhenItIsNamed_ThenItsNameIsNotAnotherKeys(char character, string name)
    {
        var characters = CreateLayout(UsLetters);
        characters[(int)Key.Backslash] = '\\';
        characters[(int)Key.IsoBackslash] = character;
        Input.SetKeyCharacters(characters);

        var printed = GetName(Key.IsoBackslash);

        Assert.Equal(name, printed);
    }

    [Fact]
    public void GivenAFrenchLayout_WhenTheLayoutChanges_ThenTheNamesFollowIt()
    {
        Input.SetKeyCharacters(CreateLayout(FrenchLetters));

        Input.SetKeyCharacters(CreateLayout(UsLetters));

        Assert.Equal("Q", GetName(Key.Q));
    }

    [Fact]
    public void GivenAFrenchLayout_WhenAKeyIsPressed_ThenItsEventIsForItsPlace()
    {
        Input.SetKeyCharacters(CreateLayout(FrenchLetters));
        var stack = MemoryStack.Create(Memory.Allocator);

        Input.SetKey(Key.Q, true);

        var events = Input.TakeEvents(stack);
        Assert.Equal(Key.Q, events[0].Key);
        stack.Destroy();
    }

    [Fact]
    public void WhenEachCharacterIsNamed_ThenItIsItselfOrItsCapital()
    {
        for (var character = '!'; character <= 'ž'; character++)
        {
            if (character is not ((>= '\u007F' and <= '\u00A0') or '\u00AD'))
            {
                var name = Encoding.UTF8.GetString(KeyCharacterNames.Get(character).AsUtf8());
                var isCapital = name == char.ToUpperInvariant(character).ToString();
                var isItself = character is 'µ' or 'ı' && name == character.ToString();

                Assert.True(isCapital || isItself, $"{character} is named {name}");
            }
        }
    }

    private static char[] CreateLayout(string letters)
    {
        var characters = new char[KeyCharacters.Count];
        letters.CopyTo(0, characters, (int)Key.A, letters.Length);
        return characters;
    }

    private static string GetName(Key key)
    {
        return Encoding.UTF8.GetString(Input.GetKeyName(key).AsUtf8());
    }
}
