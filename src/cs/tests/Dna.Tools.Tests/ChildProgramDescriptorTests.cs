// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Tools.Tests;

[CollectionDefinition(nameof(ChildProgramDescriptorTests), DisableParallelization = true)]
[Collection(nameof(ChildProgramDescriptorTests))]
public sealed class ChildProgramDescriptorTests
{
    private const int ProgramCount = 20;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    [Fact]
    public void WhenProgramsAreDestroyed_ThenTheirDescriptorsAreClosed()
    {
        SkipOnWindows();
        var countBefore = CountDescriptors();

        for (var i = 0; i < ProgramCount; i++)
        {
            _ = Run("true");
        }

        Assert.InRange(CountDescriptors(), 0, countBefore + (ProgramCount / 2));
    }

    [Fact]
    public void WhenProgramsCannotBeStarted_ThenTheirDescriptorsAreClosed()
    {
        SkipOnWindows();
        var options = new ChildProgramOptions { IsOutputRead = true };
        var countBefore = CountDescriptors();

        for (var i = 0; i < ProgramCount; i++)
        {
            Assert.True(ChildProgram.Create("dna-no-such-program"u8, options).IsError);
        }

        Assert.InRange(CountDescriptors(), 0, countBefore + (ProgramCount / 2));
    }

    [Fact]
    public void GivenAnotherProgramRuns_WhenAProgramIsCreated_ThenItGetsNoneOfItsDescriptors()
    {
        SkipOnWindows();
        var options = new ChildProgramOptions { IsOutputRead = true };
        var alone = Run("ls\n/dev/fd");
        var other = ChildProgram.Create("sort"u8, options).Value;

        var together = Run("ls\n/dev/fd");
        other.Destroy();

        Assert.Equal(alone, together);
    }

    [Fact]
    public void GivenAProgramThatWritesItsErrorsToAFile_WhenAnotherIsCreated_ThenItDoesNotGetTheFile()
    {
        SkipOnWindows();
        var alone = Run("ls\n/dev/fd");
        var folder = Directory.CreateTempSubdirectory("child program-");
        var path = Encoding.UTF8.GetBytes(Path.Combine(folder.FullName, "errors.txt"));
        var file = File.Create(FileFolder.System, path);
        var reader = File.Open(FileFolder.System, path);
        var options = new ChildProgramOptions { ErrorFile = file };
        var other = ChildProgram.Create("sort"u8, options).Value;

        var together = Run("ls\n/dev/fd");
        other.Destroy();
        file.Close();
        reader.Close();
        folder.Delete(true);

        Assert.Equal(alone, together);
    }

    [Fact]
    public void GivenAnInput_WhenTheProgramIsDestroyed_ThenAFileOpenedSinceIsStillOpen()
    {
        SkipOnWindows();
        var options = new ChildProgramOptions { Input = "a\n"u8 };
        var program = ChildProgram.Create("sort\n-o\n/dev/null"u8, options).Value;
        var folder = Directory.CreateTempSubdirectory("child program-");
        var files = Enumerable.Range(0, 4).Select(i => System.IO.File.Create(Path.Combine(folder.FullName, $"{i}"), 1)).ToArray();

        program.Destroy();

        foreach (var file in files)
        {
            file.WriteByte(1);
            file.Dispose();
        }

        folder.Delete(true);
    }

    [Fact]
    public void GivenAProgramThatClosesItsOutput_WhenItIsRead_ThenItEndsBeforeTheProgram()
    {
        SkipOnWindows();
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nexec >&-; read line"u8, options).Value;

        _ = ReadWholeOutput(ref program);

        Assert.False(program.HasEnded(out _));
        program.Destroy();
    }

    private static void SkipOnWindows()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no descriptors.");
    }

    private static int CountDescriptors()
    {
        return Directory.GetFileSystemEntries("/dev/fd").Length;
    }

    private static string Run(string argumentLines)
    {
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create(Encoding.UTF8.GetBytes(argumentLines), options).Value;
        var output = ReadWholeOutput(ref program);
        program.Destroy();
        return output;
    }

    private static string ReadWholeOutput(ref ChildProgram program)
    {
        var start = Stopwatch.GetTimestamp();
        var output = new System.Text.StringBuilder();
        var part = new byte[256];
        bool hasEnded;
        do
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            var length = program.ReadOutput(part, out hasEnded);
            _ = output.Append(Encoding.ASCII.GetString(part, 0, length));
        }
        while (!hasEnded);

        return output.ToString();
    }
}
