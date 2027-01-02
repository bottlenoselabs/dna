// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[SupportedOSPlatform("windows")]
public sealed partial class WindowsKeyboardLayoutTests
{
    private const uint KeepFromShell = 0x80;

    [Theory]
    [InlineData("00000409", "qwa;")]
    [InlineData("0000040C", "azqm")]
    [InlineData("00000407", "qwaö")]
    [InlineData("00000408", ";ςα΄")]
    public void WhenALayoutIsRead_ThenEachKeyHasWhatItTypes(string id, string expected)
    {
        Assert.SkipUnless(TargetPlatform.IsWindows, "These layouts are only on Windows.");
        var installed = GetInstalledLayouts();
        var layout = LoadLayout(id);
        Assert.NotEqual(0, layout);
        var characters = new char[KeyCharacters.Count];

        WindowsKeyboardLayout.Read(layout, characters);

        if (!installed.Contains(layout))
        {
            _ = UnloadLayout(layout);
        }

        Key[] keys = [Key.Q, Key.W, Key.A, Key.Semicolon];
        Assert.Equal(expected, string.Concat(keys.Select(key => characters[(int)key])));
    }

    private static nint[] GetInstalledLayouts()
    {
        unsafe
        {
            var layouts = new nint[ReadLayouts(0, null)];
            fixed (nint* layoutsPointer = layouts)
            {
                _ = ReadLayouts(layouts.Length, layoutsPointer);
            }

            return layouts;
        }
    }

    private static nint LoadLayout(string id)
    {
        Span<char> name = stackalloc char[id.Length + 1];
        name.Clear();
        id.CopyTo(name);
        fixed (char* namePointer = name)
        {
            unsafe
            {
                return LoadLayout(namePointer, KeepFromShell);
            }
        }
    }

    [LibraryImport(NativeLibraries.User32, EntryPoint = "GetKeyboardLayoutList")]
    private static unsafe partial int ReadLayouts(int count, nint* layouts);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "LoadKeyboardLayoutW")]
    private static unsafe partial nint LoadLayout(char* id, uint options);

    [LibraryImport(NativeLibraries.User32, EntryPoint = "UnloadKeyboardLayout")]
    private static safe partial int UnloadLayout(nint layout);
}
