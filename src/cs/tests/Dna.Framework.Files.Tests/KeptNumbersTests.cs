// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class KeptNumbersTests : IDisposable
{
    public KeptNumbersTests()
    {
        LogMessages.Capture();
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
    }

    public void Dispose()
    {
        LogMessages.Release();
        PlayerDataFolder.Delete();
    }

    [Theory]
    [InlineData("85", 85)]
    [InlineData("0", 0)]
    [InlineData("", 90)]
    [InlineData("8x", 90)]
    public void GivenAFile_WhenItsNumberIsRead_ThenAFileWithoutOneGivesTheDefault(string text, int expected)
    {
        Assert.False(Files.Replace(FileFolder.PlayerData, "number.txt"u8, Encoding.UTF8.GetBytes(text)).IsError);

        var number = KeptNumbers.Read("number.txt"u8, 90);

        Assert.Equal(expected, number);
    }

    [Fact]
    public void GivenNoFile_WhenItsNumberIsRead_ThenItIsTheDefault()
    {
        var number = KeptNumbers.Read("number.txt"u8, 90);

        Assert.Equal(90, number);
    }

    [Fact]
    public void WhenANumberIsWritten_ThenItIsRead()
    {
        KeptNumbers.Write("number.txt"u8, 100);

        var number = KeptNumbers.Read("number.txt"u8, 90);

        Assert.Equal(100, number);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenANumberHasTooManyDigits_ThenItIsAProblemAndIsNotWritten()
    {
        KeptNumbers.Write("number.txt"u8, 1000);

        Assert.Contains("at most 3 digits", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
        Assert.False(Files.Exists(FileFolder.PlayerData, "number.txt"u8));
    }
}
