// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Runtime.Tests;
using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class GameConnectionFunctionsTests : IDisposable
{
    private const string AnswerEachRequest = "while read line; do echo $line >> requests; printf '\\nclock paused 7 116\\n'; done";

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("game connection-");
    private GameConnection _connection;
    private ChildProgram _program;

    public GameConnectionFunctionsTests()
    {
        TestMemory.InitializeShared();
        _connection = GameConnection.Create();
    }

    public void Dispose()
    {
        _program.Stop();
        _program.Destroy();
        _connection.Destroy();
        _folder.Delete(true);
    }

    [Theory]
    [InlineData("clock playing 1482 61750", (int)GameClockState.Playing, true)]
    [InlineData("clock paused 1482 61750", (int)GameClockState.Paused, true)]
    [InlineData("clock recording 1482 61750", (int)GameClockState.Recording, false)]
    [InlineData("clock replaying 1482 61750", (int)GameClockState.Replaying, false)]
    public void WhenTheGamesClockIsRead_ThenItsStateStepAndTimeAreKnown(
        string line,
        int state,
        bool canPause)
    {
        _connection.IsWaiting = true;

        Assert.True(TryRead(line));

        Assert.Equal((GameClockState)state, _connection.State);
        Assert.Equal(1482, _connection.StepCount);
        Assert.Equal(TimeSpan.FromSeconds(61.75), _connection.Time);
        Assert.Equal(canPause, _connection.CanPause);
        Assert.False(_connection.IsWaiting);
    }

    [Theory]
    [InlineData("frame saved", (int)GameFrameAnswer.Saved)]
    [InlineData("frame failed", (int)GameFrameAnswer.Failed)]
    public void WhenTheGameAnswersAboutItsFrame_ThenItIsKnownAndTheClockIsStillAwaited(string line, int answer)
    {
        _connection.IsWaiting = true;

        Assert.True(TryRead(line));

        Assert.Equal((GameFrameAnswer)answer, _connection.Frame);
        Assert.True(_connection.IsWaiting);
    }

    [Theory]
    [InlineData("")]
    [InlineData("frame")]
    [InlineData("frame saved now")]
    [InlineData("clock")]
    [InlineData("clock playing")]
    [InlineData("clock playing 1")]
    [InlineData("clock playing 1 x")]
    [InlineData("clock playing -1 0")]
    [InlineData("clock playing 1 99999999999999999999")]
    [InlineData("clock playing 1 2 3")]
    [InlineData("clock stopped 1 2")]
    [InlineData("a message of the game")]
    public void WhenALineIsNotTheGamesClock_ThenNothingChanges(string line)
    {
        _connection.IsWaiting = true;

        Assert.False(TryRead(line));

        Assert.Equal(GameClockState.None, _connection.State);
        Assert.Equal(GameFrameAnswer.None, _connection.Frame);
        Assert.True(_connection.IsWaiting);
    }

    [Fact]
    public void GivenAGameThatAnswers_WhenItsClockIsAsked_ThenItIsKnown()
    {
        Start(AnswerEachRequest);

        Update();
        UpdateUntilAnswered();

        Assert.Equal(GameClockState.Paused, _connection.State);
        Assert.Equal(7, _connection.StepCount);
        Assert.Equal("clock", ReadRequests()[0]);
    }

    [Fact]
    public void GivenAGameThatHasNotAnswered_WhenTimePasses_ThenItIsNotAskedAgain()
    {
        Start("while read line; do echo $line >> requests; done");

        Update();
        Update();
        Update();
        _program.CloseInput();
        WaitForEnd();

        Assert.Equal(["clock"], ReadRequests());
    }

    [Fact]
    public void GivenAGamesOtherOutput_WhenItIsInTheMiddleOfAnAnswer_ThenTheClockIsKnown()
    {
        Start("printf 'watching fi'; printf '\\nclock playing 9 150\\n'; printf 'les\\n'; read line");

        UpdateUntilAnswered();

        Assert.Equal(9, _connection.StepCount);
    }

    private void Start(string script)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no sh.");
        var options = new ChildProgramOptions { IsOutputRead = true };
        _program = ChildProgram.Create(Encoding.UTF8.GetBytes($"sh\n-c\ncd '{_folder.FullName}'; {script}"), options).Value;
    }

    private bool TryRead(string line)
    {
        return GameConnectionFunctions.TryReadAnswer(ref _connection, Encoding.UTF8.GetBytes(line).AsSpan());
    }

    private void Update()
    {
        GameConnectionFunctions.Update(
            ref _connection,
            ref _program,
            default);
    }

    private void UpdateUntilAnswered()
    {
        var start = Stopwatch.GetTimestamp();
        while (_connection.State == GameClockState.None)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
            Update();
        }
    }

    private void WaitForEnd()
    {
        var start = Stopwatch.GetTimestamp();
        while (!_program.HasEnded(out _))
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }
    }

    private string[] ReadRequests()
    {
        return File.ReadAllLines(Path.Combine(_folder.FullName, "requests"));
    }
}
