// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Tests;

public sealed class GameListFunctionsTests
{
    [Theory]
    [InlineData(0, "/dna/games/ArenaOS/Games.ArenaOS.csproj")]
    [InlineData(1, "/dna/games/PlanetOS/Games.PlanetOS.csproj")]
    [InlineData(2, "")]
    public void WhenAProjectIsTakenByItsIndex_ThenItIsThatLineOfTheList(int index, string expected)
    {
        var games = "/dna/games/ArenaOS/Games.ArenaOS.csproj\r\n\n/dna/games/PlanetOS/Games.PlanetOS.csproj\n"u8;

        var project = GameListFunctions.GetProject(games, index);

        Assert.Equal(expected, Encoding.UTF8.GetString(project.AsUtf8()));
    }

    [Theory]
    [InlineData("/dna/games/ArenaOS/Games.ArenaOS.csproj", "ArenaOS", "/dna/games/ArenaOS")]
    [InlineData("C:\\dna\\games\\ArenaOS\\Games.ArenaOS.csproj", "ArenaOS", "C:\\dna\\games\\ArenaOS")]
    [InlineData("/dna/Other/Other.csproj", "Other", "/dna/Other")]
    public void WhenAProjectIsNamed_ThenItHasItsGamesNameAndFolder(
        string project,
        string name,
        string folder)
    {
        var path = Encoding.UTF8.GetBytes(project);

        Assert.Equal(name, Encoding.UTF8.GetString(GameListFunctions.GetName(path).AsUtf8()));
        Assert.Equal(folder, Encoding.UTF8.GetString(GameListFunctions.GetFolder(path).AsUtf8()));
    }
}
