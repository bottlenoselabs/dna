// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;

namespace bottlenoselabs.Dna.Tools.Tests;

public sealed class ChildProgramTests
{
    private const int MostPipeBytes = 1024 * 1024;
    private const int LongMessageBytes = 48 * 1024;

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
        System.IO.File.WriteAllText(path, "1\n");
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
        while (!System.IO.File.Exists(path))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }

        folder.Delete(true);
    }

    [Fact]
    public void GivenAFileForErrors_WhenProgramsWriteOneAfterTheOther_ThenItHasTheirOutputAndErrors()
    {
        var folder = Directory.CreateTempSubdirectory("child program-");
        var path = Path.Combine(folder.FullName, "to sort.txt");
        System.IO.File.WriteAllText(path, "second\nfirst\n");
        var errorPath = Path.Combine(folder.FullName, "errors.txt");
        var file = File.Create(FileFolder.System, Encoding.UTF8.GetBytes(errorPath));
        Assert.False(file.Write("start\n"u8).IsError);
        var options = new ChildProgramOptions { ErrorFile = file };

        var missing = ChildProgram.Create(Encoding.UTF8.GetBytes($"sort\n{path}.missing"), options).Value;
        Assert.NotEqual(0, WaitForExitCode(ref missing));
        var found = ChildProgram.Create(Encoding.UTF8.GetBytes($"sort\n{path}"), options).Value;
        Assert.Equal(0, WaitForExitCode(ref found));
        file.Close();

        var text = System.IO.File.ReadAllText(errorPath).ReplaceLineEndings("\n");
        Assert.StartsWith("start\n", text, StringComparison.Ordinal);
        Assert.EndsWith("first\nsecond\n", text, StringComparison.Ordinal);
        Assert.True(text.Length > "start\nfirst\nsecond\n".Length);
        missing.Destroy();
        found.Destroy();
        folder.Delete(true);
    }

    [Fact]
    public void GivenAFileForErrors_WhenTheOutputIsRead_ThenOnlyTheErrorsAreInTheFile()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var folder = Directory.CreateTempSubdirectory("child program-");
        var errorPath = Path.Combine(folder.FullName, "errors.txt");
        var file = File.Create(FileFolder.System, Encoding.UTF8.GetBytes(errorPath));
        var options = new ChildProgramOptions
        {
            IsOutputRead = true,
            ErrorFile = file
        };
        var program = ChildProgram.Create("sh\n-c\necho output; echo error >&2"u8, options).Value;

        var output = ReadWholeOutput(ref program);
        _ = WaitForExitCode(ref program);
        file.Close();

        Assert.Equal("output\n", output);
        Assert.Equal("error\n", System.IO.File.ReadAllText(errorPath));
        program.Destroy();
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
    public void WhenAProgramIsCreatedWithAnInput_ThenItGetsItAndItsOutputIsRead()
    {
        var options = new ChildProgramOptions
        {
            Input = "second\nfirst\n"u8,
            IsOutputRead = true
        };
        var program = ChildProgram.Create("sort"u8, options).Value;

        var output = ReadWholeOutput(ref program);

        Assert.Equal("first\nsecond\n", output.ReplaceLineEndings("\n"));
        Assert.Equal(0, WaitForExitCode(ref program));
        program.Destroy();
    }

    [Fact]
    public void WhenAProgramIsCreatedWithTheLongestInput_ThenItGetsAllOfIt()
    {
        var input = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("abc\n", ChildProgram.MaximumInputBytes / 4)));
        var options = new ChildProgramOptions
        {
            Input = input,
            IsOutputRead = true
        };
        var program = ChildProgram.Create("sort"u8, options).Value;

        var output = ReadWholeOutput(ref program);

        Assert.Equal(Encoding.UTF8.GetString(input), output.ReplaceLineEndings("\n"));
        program.Destroy();
    }

    [Fact]
    public void GivenAProgramThatReadsItsInput_WhenPartsAreWritten_ThenItGetsThemInOrder()
    {
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sort"u8, options).Value;

        Assert.False(program.WriteInput("second\nfi"u8).IsError);
        Assert.False(program.WriteInput("rst\n"u8).IsError);
        program.CloseInput();

        Assert.Equal("first\nsecond\n", ReadWholeOutput(ref program).ReplaceLineEndings("\n"));
        program.Destroy();
    }

    [Fact]
    public void GivenAProgramThatAnswers_WhenItIsWrittenTo_ThenItsAnswerIsReadWhileItRuns()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nread line; echo \"got $line\"; read line"u8, options).Value;

        Assert.False(program.WriteInput("pause\n"u8).IsError);

        Assert.Equal("got pause\n", ReadOutput(ref program, "got pause\n".Length));
        Assert.False(program.HasEnded(out _));
        program.Destroy();
    }

    [Fact]
    public void GivenAProgramThatHasEnded_WhenItIsWrittenTo_ThenItIsAnErrorAndThisProgramGoesOn()
    {
        var program = ChildProgram.Create("sort\n--version"u8).Value;
        _ = WaitForExitCode(ref program);

        Assert.Equal(ErrorCode.NativeFunctionFailed, program.WriteInput("pause\n"u8).Error.Code);

        program.Destroy();
    }

    [Fact]
    public void WhenAProgramsOutputIsNotRead_ThenItIsInTheStandardError()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var program = ChildProgram.Create("sh\n-c\ntest /dev/fd/1 -ef /dev/fd/2"u8).Value;

        Assert.Equal(0, WaitForExitCode(ref program));
        program.Destroy();
    }

    [Fact]
    public void GivenAProgramThatDoesNotRead_WhenItsInputIsFull_ThenAWriteIsAnErrorAndDoesNotWait()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows waits until there's room.");
        var program = ChildProgram.Create("sleep\n60"u8).Value;
        var part = new byte[ChildProgram.MaximumWriteBytes];
        var writtenBytes = 0;

        while (writtenBytes < MostPipeBytes && !program.WriteInput(part).IsError)
        {
            writtenBytes += part.Length;
        }

        Assert.InRange(writtenBytes, part.Length, MostPipeBytes - 1);
        program.Stop();
        program.Destroy();
    }

    [Fact]
    public void GivenAProgramThatDoesNotRead_WhenALongMessageIsWritten_ThenThereIsRoomForAllOfIt()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows waits until there's room.");
        var program = ChildProgram.Create("ping\n-n\n60\n127.0.0.1"u8).Value;
        var part = new byte[ChildProgram.MaximumWriteBytes];

        for (var writtenBytes = 0; writtenBytes < LongMessageBytes; writtenBytes += part.Length)
        {
            Assert.False(program.WriteInput(part).IsError);
        }

        program.Stop();
        program.Destroy();
    }

    [Fact]
    public void WhenTooMuchIsWrittenAtOnce_ThenItIsOutOfRange()
    {
        var program = ChildProgram.Create("sort"u8).Value;

        Assert.Equal(ErrorCode.OutOfRange, program.WriteInput(new byte[ChildProgram.MaximumWriteBytes + 1]).Error.Code);

        program.Destroy();
    }

    [Fact]
    public void GivenAClosedInput_WhenItIsWrittenTo_ThenItIsAnError()
    {
        var program = ChildProgram.Create("sort"u8).Value;
        program.CloseInput();

        Assert.Equal(ErrorCode.Destroyed, program.WriteInput("pause\n"u8).Error.Code);

        program.Destroy();
    }

    [Fact]
    public void GivenAnIgnoredBrokenPipe_WhenAProgramIsCreated_ThenItStillEndsOnOne()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no signals.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sh\n-c\nkill -PIPE $$; echo ignored"u8, options).Value;

        Assert.Equal(string.Empty, ReadWholeOutput(ref program));
        Assert.Equal(128 + 13, WaitForExitCode(ref program));
        program.Destroy();
    }

    [Fact]
    public void WhenAProgramIsCreatedWithTooLongAnInput_ThenItIsOutOfRange()
    {
        var options = new ChildProgramOptions { Input = new byte[ChildProgram.MaximumInputBytes + 1] };

        Assert.Equal(ErrorCode.OutOfRange, ChildProgram.Create("sort"u8, options).Error.Code);
    }

    [Fact]
    public void GivenAProgramThatWaits_WhenItsOutputIsRead_ThenThereIsNoneAndItHasNotEnded()
    {
        var options = new ChildProgramOptions { IsOutputRead = true };
        var program = ChildProgram.Create("sort"u8, options).Value;

        var length = program.ReadOutput(new byte[16], out var hasEnded);

        Assert.Equal(0, length);
        Assert.False(hasEnded);
        program.Destroy();
    }

    [Fact]
    public void GivenAProgramThatWaits_WhenItIsStopped_ThenItEnds()
    {
        var program = ChildProgram.Create("sort"u8).Value;

        program.Stop();

        Assert.Equal(OperatingSystem.IsWindows() ? 1 : 128 + 2, WaitForExitCode(ref program));
        program.Stop();
        program.Destroy();
    }

    [Fact]
    public void GivenAnotherProgramWasStarted_WhenTheFirstEnds_ThenItsOutputEnds()
    {
        var options = new ChildProgramOptions { IsOutputRead = true };
        var first = ChildProgram.Create("sort"u8, options).Value;
        var second = ChildProgram.Create("sort"u8, options).Value;

        first.CloseInput();
        var output = ReadWholeOutput(ref first);

        Assert.Equal(string.Empty, output);
        Assert.False(second.HasEnded(out _));
        first.Destroy();
        second.Destroy();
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
        Assert.Equal(0, program.ReadOutput(new byte[16], out var hasOutputEnded));
        Assert.True(hasOutputEnded);
        Assert.True(program.WriteInput("pause\n"u8).IsError);
        program.Stop();
        program.CloseInput();
        program.Destroy();
    }

    private static string ReadWholeOutput(ref ChildProgram program)
    {
        var start = Stopwatch.GetTimestamp();
        var output = new MemoryStream();
        var part = new byte[256];
        bool hasEnded;
        do
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            output.Write(part, 0, program.ReadOutput(part, out hasEnded));
        }
        while (!hasEnded);

        return Encoding.UTF8.GetString(output.ToArray());
    }

    private static string ReadOutput(ref ChildProgram program, int length)
    {
        var start = Stopwatch.GetTimestamp();
        var output = new byte[length];
        var count = 0;
        while (count < length)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            count += program.ReadOutput(output.AsSpan(count), out _);
        }

        return Encoding.UTF8.GetString(output);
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
