// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class DiagnosticsFunctionsTests : IDisposable
{
    private Diagnostics _diagnostics;

    public DiagnosticsFunctionsTests()
    {
        TestMemory.InitializeShared();
        _diagnostics = Diagnostics.Create();
    }

    public void Dispose()
    {
        _diagnostics.Destroy();
        Assert.False(_diagnostics.IsAlive);
    }

    [Theory]
    [InlineData("09:05:07.042 info: Ada joined", "Info  Ada joined")]
    [InlineData("09:05:07.042 dbug: Ada joined", "Debug  Ada joined")]
    [InlineData("09:05:07.042 warn (Systems/Storm.cs:41): Low (very): memory", "Warning Systems/Storm.cs:41 Low (very): memory")]
    [InlineData("09:05:07.042 fail: x.cs(1,2): error CS1: Not a build's", "Error  x.cs(1,2): error CS1: Not a build's")]
    [InlineData("09:05:07.042 info: ", "Info  ")]
    [InlineData("crit: The storm has no eye", "Error  The storm has no eye")]
    [InlineData("Unhandled exception. System.Exception: No", "Error  Unhandled exception. System.Exception: No")]
    [InlineData("/games/Fake/Systems/Storm.cs(41,9): error CS0103: The name 'x' does not exist [/games/Fake/Games.Fake.csproj]", "Error Systems/Storm.cs:41 CS0103: The name 'x' does not exist")]
    [InlineData("/games/Fake2/Storm.cs(41): warning CS1: Of a list[0]", "Warning Storm.cs:41 CS1: Of a list[0]")]
    [InlineData("/games/Fake/Games.Fake.csproj : error NU1101: No package [/games/Fake/Games.Fake.csproj]", "Error Games.Fake.csproj NU1101: No package")]
    [InlineData("A.cs(1,2): warning X1: Failed: error CS5: bad", "Warning A.cs:1 X1: Failed: error CS5: bad")]
    [InlineData("MSBUILD : error MSB1009: Project file does not exist.", "Error MSBUILD MSB1009: Project file does not exist.")]
    [InlineData("/dna/Game.targets(12,5): error : Cook first [/games/Fake/Games.Fake.csproj]", "Error Game.targets:12 Cook first")]
    [InlineData("/games/Fake/assets/raw/a.slang(3,12): error E30015: undefined identifier", "Error assets/raw/a.slang:3 E30015: undefined identifier")]
    [InlineData("assetyard: error: The image 'a.png' is empty.", "Error assetyard The image 'a.png' is empty.")]
    [InlineData("assetyard: Cooked 9 assets.", "Info  assetyard: Cooked 9 assets.")]
    [InlineData("09:05 fail: Not a log's time", "Info  09:05 fail: Not a log's time")]
    [InlineData("09:05:07.042 oops: Not a level", "Info  09:05:07.042 oops: Not a level")]
    [InlineData("The player saw: error after error", "Info  The player saw: error after error")]
    [InlineData("  indented", "Info    indented")]
    public void WhenALineIsAdded_ThenItsLevelSourceAndMessageAreKnown(string line, string expected)
    {
        Add(line);

        Assert.Equal([expected], DiagnosticsText.Read(_diagnostics));
    }

    [Fact]
    public void WhenALineOfALogIsAdded_ThenItHasTheTimeOfTheLog()
    {
        Add("09:05:07.042 info: Ada joined");

        Assert.Equal(new TimeSpan(0, 9, 5, 7, 42), _diagnostics.Entries[0].Time.Subtract(default));
    }

    [Fact]
    public void WhenALineIsRepeated_ThenItIsOneEntryWithACountAndTheNewestTime()
    {
        Add(
            "09:05:07.042 warn (A.cs:1): Slow",
            "09:05:08.042 warn (A.cs:1): Slow",
            "09:05:09.042 warn (A.cs:2): Slow",
            "09:05:09.042 fail (A.cs:2): Slow",
            "09:05:09.042 fail (A.cs:2): Slower");

        Assert.Equal(["2 x Warning A.cs:1 Slow", "Warning A.cs:2 Slow", "Error A.cs:2 Slow", "Error A.cs:2 Slower"], DiagnosticsText.Read(_diagnostics));
        Assert.Equal(8, _diagnostics.Entries[0].Time.Second);
        Assert.Equal((2, 3), (_diagnostics.ErrorCount, _diagnostics.WarningCount));
    }

    [Fact]
    public void WhenIndentedLinesAndCallsAreAdded_ThenTheyBelongToTheEntryBefore()
    {
        Add(
            "a.slang(3,12): error E1: undefined",
            "    3 | return missing;",
            string.Empty,
            "/games/Fake/a.slang(1,8): note: see here",
            "crit: No eye",
            "crashed at driver.dll +0x1",
            "at +0x12 +0x34",
            "Next");

        Assert.Equal(["Error a.slang:3 E1: undefined\n    3 | return missing;\n/games/Fake/a.slang(1,8): note: see here", "Error  No eye\ncrashed at driver.dll +0x1\nat +0x12 +0x34", "Info  Next"], DiagnosticsText.Read(_diagnostics));
        Assert.Equal((2, 1), (_diagnostics.ErrorCount, _diagnostics.InfoCount));
    }

    [Fact]
    public void GivenARepeatedEntry_WhenALineContinuesIt_ThenOnlyTheLastRepeatHasIt()
    {
        Add("Slow", "Slow", "Slow");

        Add("  in the storm");

        Assert.Equal(["2 x Info  Slow", "Info  Slow\n  in the storm"], DiagnosticsText.Read(_diagnostics));
    }

    [Fact]
    public void WhenAnEntryIsContinuedForTooLong_ThenTheRestIsLeftOut()
    {
        Add("Start");

        for (var i = 0; i < Diagnostics.MaximumMessageBytes; i += 1000)
        {
            Add(" " + new string('a', 1500));
        }

        Assert.InRange(Assert.Single(DiagnosticsText.Read(_diagnostics)).Length, Diagnostics.MaximumMessageBytes - 2000, Diagnostics.MaximumMessageBytes + 100);
    }

    [Fact]
    public void GivenAsManyEntriesAsFit_WhenTheLastIsContinued_ThenNoneIsDropped()
    {
        for (var i = 0; i < Diagnostics.MaximumEntryCount; i++)
        {
            Add($"{i}");
        }

        Add("  more");

        Assert.Equal(Diagnostics.MaximumEntryCount, _diagnostics.Entries.Count);
        Assert.Equal("Info  2047\n  more", DiagnosticsText.Read(_diagnostics)[^1]);
    }

    [Fact]
    public void WhenTheTextIsFull_ThenTheOldestEntriesAreDroppedAndTheNumbersOfTheOthersStay()
    {
        for (var i = 1; i <= 200; i++)
        {
            Add($"{i} " + new string('a', 6000));
        }

        var texts = DiagnosticsText.Read(_diagnostics);
        Assert.InRange(texts.Length, 40, 90);
        Assert.StartsWith("Info  200 a", texts[^1], StringComparison.Ordinal);
        Assert.StartsWith($"Info  {_diagnostics.FirstNumber} a", texts[0], StringComparison.Ordinal);
        Assert.Equal(200, _diagnostics.FirstNumber + texts.Length - 1);
    }

    [Fact]
    public void GivenEntries_WhenTheyAreCleared_ThenThereAreNoneAndTheNumbersGoOn()
    {
        Add("One", "crit: Two");

        DiagnosticsFunctions.Clear(ref _diagnostics);
        Add("  Three");

        Assert.Equal(["Info    Three"], DiagnosticsText.Read(_diagnostics));
        Assert.Equal("  Three".Length, _diagnostics.Text.Length);
        Assert.Equal((0, 1, 3), (_diagnostics.ErrorCount, _diagnostics.InfoCount, _diagnostics.FirstNumber));
    }

    [Theory]
    [InlineData("", true, true)]
    [InlineData("LOW", true, true)]
    [InlineData("storm.cs", true, true)]
    [InlineData("cs:41Low", true, false)]
    [InlineData("rain", true, false)]
    [InlineData("", false, false)]
    public void GivenAFilter_WhenAnEntryIsLookedFor_ThenItsMessageSourceAndLevelDecide(
        string search,
        bool isShowingErrors,
        bool isShown)
    {
        Add("09:05:07.042 fail (Systems/Storm.cs:41): Low memory");
        _ = _diagnostics.Search.Append(Encoding.UTF8.GetBytes(search));
        _diagnostics.IsShowingErrors = isShowingErrors;

        Assert.Equal(isShown, DiagnosticsPanel.IsShown(_diagnostics, _diagnostics.Entries[0]));
    }

    private void Add(params string[] lines)
    {
        foreach (var line in lines)
        {
            DiagnosticsFunctions.AddLine(
                ref _diagnostics,
                Encoding.UTF8.GetBytes(line),
                "/games/Fake"u8);
        }
    }
}
