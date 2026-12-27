// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.WatchCode.Tests;

public sealed class CodeErrorTests
{
    private static readonly string Folder = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "dna", "Game"));
    private static readonly string Project = Path.Combine(Folder, "Game.csproj");

    [Fact]
    public void GivenAFileOfTheProject_WhenItsErrorIsRead_ThenItIsNamedFromTheProjectsFolder()
    {
        var file = Path.Combine(Folder, "Systems", "Move.cs");

        var error = CodeError.Parse($"{file}(11,44): error CS0103: The name 'oops[0]' does not exist [{Project}]");

        Assert.Equal(new CodeError("Systems/Move.cs:11", "CS0103: The name 'oops[0]' does not exist"), error);
    }

    [Fact]
    public void GivenAFileOutsideTheProject_WhenItsErrorIsRead_ThenItHasOnlyItsName()
    {
        var file = Path.Combine(Path.GetTempPath(), "dna", "Shared", "Maths.cs");

        Assert.Equal(new CodeError("Maths.cs:3", "CS1002: ; expected"), CodeError.Parse($"{file}(3,1): error CS1002: ; expected [{Project}]"));
    }

    [Fact]
    public void GivenAnErrorWithoutAProject_WhenItIsRead_ThenItHasOnlyItsFilesName()
    {
        Assert.Equal(new CodeError("Game.csproj:5", "MSB4025: It couldn't be loaded."), CodeError.Parse($"{Project}(5,3): error MSB4025: It couldn't be loaded."));
    }

    [Theory]
    [InlineData("MSBUILD : error MSB1009: Project file does not exist.", "MSBUILD", "MSB1009: Project file does not exist.")]
    [InlineData("Zero : error : It stopped.", "Zero", "It stopped.")]
    [InlineData("It stopped.\nAt once.\n", "", "It stopped. At once.")]
    public void GivenAnErrorWithoutALine_WhenItIsRead_ThenItKeepsItsMessage(
        string text,
        string source,
        string message)
    {
        Assert.Equal(new CodeError(source, message), CodeError.Parse(text));
    }
}
