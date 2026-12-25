// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Tools.Tests;

public sealed class ChildProgramTests
{
    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    [Fact]
    public void GivenAProgramThatReadsItsInput_WhenTheInputIsClosed_ThenItEnds()
    {
        var program = ChildProgram.Create("sort"u8).Value;
        Assert.True(program.IsAlive);
        Assert.False(program.HasEnded(out _));

        program.CloseInput();

        Assert.Equal(0, WaitForExitCode(ref program));
        program.Destroy();
        Assert.False(program.IsAlive);
    }

    [Fact]
    public void GivenTwoProgramsThatReadTheirInput_WhenTheInputOfOneIsClosed_ThenOnlyThatOneEnds()
    {
        var first = ChildProgram.Create("sort"u8).Value;
        var second = ChildProgram.Create("sort"u8).Value;

        first.CloseInput();

        Assert.Equal(0, WaitForExitCode(ref first));
        Assert.False(second.HasEnded(out _));
        second.CloseInput();
        Assert.Equal(0, WaitForExitCode(ref second));
        first.Destroy();
        second.Destroy();
    }

    [Fact]
    public void WhenAProgramIsCreatedWithArguments_ThenItGetsThemAndGivesItsExitCode()
    {
        var folder = Directory.CreateTempSubdirectory("child program-");
        var path = Path.Combine(folder.FullName, "to sort.txt");
        File.WriteAllText(path, "1\n");
        var found = ChildProgram.Create(Encoding.UTF8.GetBytes($"sort\r\n{path}\r\n")).Value;
        var missing = ChildProgram.Create(Encoding.UTF8.GetBytes($"sort\n{path}.missing\n")).Value;

        Assert.Equal(0, WaitForExitCode(ref found));
        Assert.NotEqual(0, WaitForExitCode(ref missing));

        found.Destroy();
        missing.Destroy();
        folder.Delete(true);
    }

    [Fact]
    public void GivenAProgramThatReadsItsInput_WhenItIsDestroyed_ThenItsInputEnds()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var folder = Directory.CreateTempSubdirectory("child program-");
        var path = Path.Combine(folder.FullName, "ended");
        var program = ChildProgram.Create(Encoding.UTF8.GetBytes($"sh\n-c\ncat; echo > '{path}'")).Value;

        program.Destroy();

        var start = Stopwatch.GetTimestamp();
        while (!File.Exists(path))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }

        folder.Delete(true);
    }

    [Fact]
    public void WhenAProgramIsKilled_ThenItsExitCodeHasTheSignal()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no signals.");
        var program = ChildProgram.Create("sh\n-c\nkill -9 $$"u8).Value;

        Assert.Equal(128 + 9, WaitForExitCode(ref program));
        program.Destroy();
    }

    [Fact]
    public void WhenAProgramThatIsNotThereIsCreated_ThenItIsAnError()
    {
        Assert.True(ChildProgram.Create("dna-no-such-program"u8).IsError);
    }

    [Fact]
    public void WhenAProgramIsCreatedWithoutArguments_ThenItIsOutOfRange()
    {
        Assert.Equal(ErrorCode.OutOfRange, ChildProgram.Create(default).Error.Code);
        Assert.Equal(ErrorCode.OutOfRange, ChildProgram.Create("\n\n"u8).Error.Code);
    }

    [Fact]
    public void WhenAProgramIsCreatedWithAZeroByte_ThenItIsOutOfRange()
    {
        Assert.Equal(ErrorCode.OutOfRange, ChildProgram.Create("sort\0"u8).Error.Code);
    }

    [Fact]
    public void WhenAProgramIsCreatedWithTooManyBytes_ThenItIsOutOfRange()
    {
        var tooLong = new byte[ChildProgram.MaximumArgumentBytes + 1];
        tooLong.AsSpan().Fill((byte)'a');

        Assert.Equal(ErrorCode.OutOfRange, ChildProgram.Create(tooLong).Error.Code);
    }

    [Fact]
    public void WhenAProgramIsCreatedWithTheMostBytes_ThenTheyFitAndTheProgramIsNotFound()
    {
        var longest = new byte[ChildProgram.MaximumArgumentBytes];
        longest.AsSpan().Fill((byte)'a');

        Assert.Equal(ErrorCode.NativeFunctionFailed, ChildProgram.Create(longest).Error.Code);
    }

    [Fact]
    public void WhenAProgramIsCreatedWithTooManyArguments_ThenItIsOutOfRange()
    {
        var tooMany = string.Concat(Enumerable.Repeat("a\n", ChildProgram.MaximumArgumentCount + 1));

        Assert.Equal(ErrorCode.OutOfRange, ChildProgram.Create(Encoding.UTF8.GetBytes(tooMany)).Error.Code);
    }

    [Fact]
    public void GivenADefaultProgram_WhenItIsUsed_ThenItIsNotAliveAndCanBeDestroyed()
    {
        var program = default(ChildProgram);

        Assert.False(program.IsAlive);
        Assert.False(program.HasEnded(out _));
        program.CloseInput();
        program.Destroy();
    }

    private static int WaitForExitCode(ref ChildProgram program)
    {
        var start = Stopwatch.GetTimestamp();
        int exitCode;
        while (!program.HasEnded(out exitCode))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }

        return exitCode;
    }
}
