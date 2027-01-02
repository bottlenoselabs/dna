// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[SupportedOSPlatform("macos")]
public sealed partial class AppleKeyboardLayoutTests
{
    [Theory]
    [InlineData("com.apple.keylayout.US", "qwa;")]
    [InlineData("com.apple.keylayout.French", "azqm")]
    [InlineData("com.apple.keylayout.German", "qwaö")]
    [InlineData("com.apple.keylayout.Greek", ";ςα΄")]
    public void WhenALayoutIsRead_ThenEachKeyHasWhatItTypes(string id, string expected)
    {
        Assert.SkipUnless(TargetPlatform.IsMacOS, "These layouts are only on a Mac.");
        var layouts = FindLayouts(id);
        var characters = new char[KeyCharacters.Count];

        AppleKeyboardLayout.Read(ObjectiveC.Send(layouts, ObjectiveC.Selector("firstObject"u8)), characters);

        Objects.Release(layouts);
        Key[] keys = [Key.Q, Key.W, Key.A, Key.Semicolon];
        Assert.Equal(expected, string.Concat(keys.Select(key => characters[(int)key])));
    }

    [Fact]
    public void GivenNoLayout_WhenItIsRead_ThenNoKeyHasACharacter()
    {
        Assert.SkipUnless(TargetPlatform.IsMacOS, "These layouts are only on a Mac.");
        var characters = new char[KeyCharacters.Count];
        characters[(int)Key.Q] = 'q';

        AppleKeyboardLayout.Read(0, characters);

        Assert.All(characters, character => Assert.Equal(default, character));
    }

    [Fact]
    public void WhenTheLayoutIsUpdated_ThenTheKeysHaveThePlayersLayout()
    {
        Assert.SkipUnless(TargetPlatform.IsMacOS, "These layouts are only on a Mac.");
        Assert.False(Input.Initialize().IsError);
        var expected = GetPlayersKeyCharacters();

        AppleKeyboardLayout.Update();

        var updated = GetKeyCharacters();
        AppleKeyboardLayout.Shutdown();
        Input.Shutdown();
        Assert.Equal(expected, updated);
    }

    [Fact]
    public void GivenAnUpdatedLayout_WhenTheInputRestarts_ThenTheLayoutIsReadAgain()
    {
        Assert.SkipUnless(TargetPlatform.IsMacOS, "These layouts are only on a Mac.");
        Assert.False(Input.Initialize().IsError);
        var expected = GetPlayersKeyCharacters();
        AppleKeyboardLayout.Update();

        AppleKeyboardLayout.Shutdown();
        Input.Shutdown();
        Assert.False(Input.Initialize().IsError);
        AppleKeyboardLayout.Update();

        var updated = GetKeyCharacters();
        AppleKeyboardLayout.Shutdown();
        Input.Shutdown();
        Assert.Equal(expected, updated);
    }

    private static char[] GetPlayersKeyCharacters()
    {
        var characters = new char[KeyCharacters.Count];
        var layout = MacOS.CopyKeyboardLayout();
        AppleKeyboardLayout.Read(layout, characters);
        Objects.Release(layout);
        Input.SetKeyCharacters(characters);
        var playersCharacters = GetKeyCharacters();
        Input.SetKeyCharacters(new char[KeyCharacters.Count]);
        return playersCharacters;
    }

    private static char[] GetKeyCharacters()
    {
        return [.. Enum.GetValues<Key>().Select(Input.GetKeyCharacter)];
    }

    private static nint FindLayouts(string id)
    {
        var name = Objects.CreateString(System.Text.Encoding.UTF8.GetBytes(id));
        var property = Objects.CreateString("TISPropertyInputSourceID"u8);
        var filter = Objects.New("NSMutableDictionary"u8);
        ObjectiveC.SendVoid(
            filter,
            ObjectiveC.Selector("setObject:forKey:"u8),
            name,
            property);
        var layouts = CreateLayoutList(filter, 1);
        Objects.Release(filter);
        Objects.Release(property);
        Objects.Release(name);
        return layouts;
    }

    [LibraryImport(NativeLibraries.Carbon, EntryPoint = "TISCreateInputSourceList")]
    private static safe partial nint CreateLayoutList(nint filter, byte isEveryInstalledIncluded);
}
