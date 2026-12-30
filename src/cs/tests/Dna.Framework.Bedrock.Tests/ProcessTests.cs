// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class ProcessTests
{
    [Fact]
    public void WhenTheCommandLineIsRead_ThenItsArgumentsEndWithAZero()
    {
        var arguments = new byte[Process.MaximumArgumentsLength];

        var length = Process.ReadArguments(arguments);

        Assert.InRange(length, 0, arguments.Length);
        Assert.True(length == 0 || arguments[length - 1] == 0);
    }

    [Fact]
    public void WhenTheCommandLineIsRead_ThenItsArgumentsAreThoseThatDotNetSees()
    {
        var arguments = new byte[Process.MaximumArgumentsLength];

        var length = Process.ReadArguments(arguments);

        Assert.Equal(Environment.GetCommandLineArgs()[1..], ToStrings(arguments.AsSpan(0, length)));
    }

    [Fact]
    public void WhenRandomBytesAreAskedForTwice_ThenTheyDiffer()
    {
        Span<byte> first = stackalloc byte[32];
        Span<byte> second = stackalloc byte[32];

        var isFirstFilled = Process.TryGetRandom(first);
        var isSecondFilled = Process.TryGetRandom(second);

        Assert.True(isFirstFilled && isSecondFilled);
        Assert.False(first.SequenceEqual(second));
    }

    [Fact]
    public void WhenMoreRandomBytesAreAskedForThanTheOperatingSystemGives_ThenNoneAreGiven()
    {
        Assert.False(Process.TryGetRandom(new byte[257]));
    }

    [Theory]
    [InlineData("game.exe --frames 600", new[] { "--frames", "600" })]
    [InlineData("\"C:\\Program Files\\game.exe\" --no-window", new[] { "--no-window" })]
    [InlineData("\"C:\\Program Files\\game.exe\"", new string[0])]
    [InlineData("game.exe   ", new string[0])]
    [InlineData("game.exe \"a b\"\tc", new[] { "a b", "c" })]
    [InlineData("game.exe a\\b \\\\server\\share", new[] { "a\\b", "\\\\server\\share" })]
    [InlineData("game.exe a\\\\\\\"b", new[] { "a\\\"b" })]
    [InlineData("game.exe a\\\\\"b c\"", new[] { "a\\b c" })]
    [InlineData("game.exe \"a\"\"b\"", new[] { "a\"b" })]
    [InlineData("game.exe \"\" x", new[] { "", "x" })]
    [InlineData("game.exe é😀", new[] { "é😀" })]
    [SupportedOSPlatform("windows")]
    public void WhenAWindowsCommandLineIsSplit_ThenItsArgumentsAreAsWindowsSplitsThem(string commandLine, string[] expected)
    {
        var arguments = new byte[Process.MaximumArgumentsLength];

        var length = Process.SplitArgumentsOnWindows(commandLine, arguments);

        Assert.Equal(expected, ToStrings(arguments.AsSpan(0, length)));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void WhenAWindowsCommandLineIsSplit_ThenItIsReadOnlyIfItsArgumentsFit()
    {
        var arguments = new byte[8];

        Assert.Equal(-1, Process.SplitArgumentsOnWindows("game.exe --frames 600", arguments));
        Assert.Equal(-1, Process.SplitArgumentsOnWindows("game.exe \\\\\\\\\\\\\\\\\\\\", arguments));
        Assert.Equal(9, Process.SplitArgumentsOnWindows("game.exe --frames", new byte[9]));
    }

    private static string[] ToStrings(ReadOnlySpan<byte> arguments)
    {
        if (arguments.IsEmpty)
        {
            return [];
        }

        return Encoding.UTF8.GetString(arguments[..^1]).Split('\0');
    }

    [Fact]
    public void WhenAProgramsPathDoesNotFit_ThenItIsNotStarted()
    {
        Assert.False(Process.StartProgram(new byte[4096], "a\0"u8, false));
    }

    [Fact]
    public void WhenAProgramHasNoPath_ThenItIsNotStarted()
    {
        Assert.False(Process.StartProgram(default, "a\0"u8, false));
    }

    [Fact]
    public void WhenAProgramsArgumentHasNoEnd_ThenItIsNotStarted()
    {
        Assert.False(Process.StartProgram("a"u8, "a"u8, false));
    }

    [Fact]
    public void WhenAProgramHasTooManyArguments_ThenItIsNotStarted()
    {
        Assert.False(Process.StartProgram("a"u8, "a\0b\0c\0d\0e\0"u8, false));
    }

    [Theory]
    [InlineData("a b\0")]
    [InlineData("a\tb\0")]
    [InlineData("a\"b\0")]
    public void WhenWindowsWouldSplitAProgramsArgument_ThenItIsNotStarted(string arguments)
    {
        Assert.False(Process.StartProgram("a"u8, Encoding.UTF8.GetBytes(arguments), false));
    }
}
