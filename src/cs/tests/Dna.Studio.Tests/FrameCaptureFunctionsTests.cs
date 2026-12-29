// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Runtime.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class FrameCaptureFunctionsTests : IDisposable
{
    private const string SaveFrame = "cp frame.png \"${line#capture }\"\nprintf '\\nclock paused 1482 24700\\nframe saved\\n'";
    private const string FailFrame = "printf '\\nclock paused 1482 24700\\nframe failed\\n'";
    private const string EndGame = "exit 0";

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private FrameCapture _capture;
    private GameRun _run;

    public FrameCaptureFunctionsTests()
    {
        TestMemory.InitializeShared();
        Assert.False(Files.SetGameId(Encoding.UTF8.GetBytes("dna-" + Guid.NewGuid().ToString("N")[..16])).IsError);
        _capture = FrameCapture.Create();
        _run = GameRun.Create();
    }

    public void Dispose()
    {
        _capture.Destroy();
        _run.Destroy();
        GpuDevice.Shutdown();
        PlayerDataFolder.Delete();
    }

    [Fact]
    public void WhenAFrameIsCaptured_ThenItsPictureGameAndStepAreShown()
    {
        InitializeGpuOrSkip();
        using var game = StartGame(SaveFrame);

        Capture();

        Assert.Equal(FrameCaptureStatus.Captured, _capture.Status);
        Assert.Equal((3, 2), (_capture.Picture.Width, _capture.Picture.Height));
        Assert.Equal("Fake", Utf8Strings.ToString(_capture.GameName));
        Assert.Equal(1482, _capture.StepCount);
        Assert.True(FrameCaptureFunctions.CanCapture(_capture, _run));
    }

    [Fact]
    public void GivenACapturedFrame_WhenAnotherIsCaptured_ThenItTakesTheFirstOnesPlace()
    {
        InitializeGpuOrSkip();
        using var game = StartGame(SaveFrame);
        Capture();
        var first = _capture.Picture;

        Capture();

        Assert.False(first.IsAlive);
        Assert.True(_capture.Picture.IsAlive);
        Assert.Equal("Fake", Utf8Strings.ToString(_capture.GameName));
    }

    [Fact]
    public void GivenACapturedFrame_WhenItIsRemoved_ThenThereIsNone()
    {
        InitializeGpuOrSkip();
        using var game = StartGame(SaveFrame);
        Capture();

        _capture.IsRemoveAsked = true;
        FrameCaptureFunctions.Update(ref _capture, ref _run);

        Assert.Equal(FrameCaptureStatus.None, _capture.Status);
        Assert.False(_capture.Picture.IsAlive);
        Assert.False(_capture.IsRemoveAsked);
    }

    [Theory]
    [InlineData(FailFrame, (int)FrameCaptureStatus.Failed)]
    [InlineData(EndGame, (int)FrameCaptureStatus.GameEnded)]
    public void GivenACapturedFrame_WhenTheNextIsNotCaptured_ThenTheLastOneStays(string answer, int status)
    {
        InitializeGpuOrSkip();
        using var game = StartGame($"if [ -e captured ]; then\n{answer}\nelse\n: > captured\n{SaveFrame}\nfi");
        Capture();

        Capture();

        Assert.Equal((FrameCaptureStatus)status, _capture.Status);
        Assert.True(_capture.Picture.IsAlive);
    }

    [Fact]
    public void WhenAGameEndsRightAfterItsFrameIsSaved_ThenTheFrameIsShown()
    {
        InitializeGpuOrSkip();
        using var game = StartGame($"{SaveFrame}\nexit 0");
        FrameCaptureFunctions.Capture(ref _capture, ref _run);
        var start = Stopwatch.GetTimestamp();
        while (_run.IsRunning)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
            GameRunFunctions.Update(ref _run);
        }

        FrameCaptureFunctions.Update(ref _capture, ref _run);

        Assert.Equal(FrameCaptureStatus.Captured, _capture.Status);
        Assert.Equal(1482, _capture.StepCount);
    }

    [Theory]
    [InlineData((int)FrameCaptureStatus.Failed)]
    [InlineData((int)FrameCaptureStatus.GameEnded)]
    public void GivenAFrameThatWasNotCaptured_WhenTheNextGameIsBuilt_ThenTheProblemIsNoLongerShown(int status)
    {
        _capture.Status = (FrameCaptureStatus)status;
        _run.Step = GameRunStep.Building;

        FrameCaptureFunctions.Update(ref _capture, ref _run);

        Assert.Equal(FrameCaptureStatus.None, _capture.Status);
    }

    [Fact]
    public void GivenAFileThatIsNotAFrame_WhenAFrameIsCaptured_ThenItFails()
    {
        InitializeGpuOrSkip();
        using var game = StartGame($"echo text > frame.png\n{SaveFrame}");

        Capture();

        Assert.Equal(FrameCaptureStatus.Failed, _capture.Status);
        Assert.False(_capture.Picture.IsAlive);
    }

    [Theory]
    [InlineData((int)GameClockState.None, false)]
    [InlineData((int)GameClockState.Playing, true)]
    [InlineData((int)GameClockState.Paused, true)]
    [InlineData((int)GameClockState.Recording, true)]
    [InlineData((int)GameClockState.Replaying, true)]
    public void GivenTheStateOfAGame_WhenAskedIfItsFrameCanBeCaptured_ThenItSaysSo(int state, bool canCapture)
    {
        _run.Connection.State = (GameClockState)state;

        Assert.Equal(canCapture, FrameCaptureFunctions.CanCapture(_capture, _run));

        _capture.Status = FrameCaptureStatus.Waiting;
        Assert.False(FrameCaptureFunctions.CanCapture(_capture, _run));
    }

    private static void InitializeGpuOrSkip()
    {
        Assert.SkipWhen(GpuDevice.Api == GpuApi.None, "Built without a GPU, so there are no pictures.");
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
    }

    private FakeGame StartGame(string answerCapture)
    {
        var play = $"while read -r line; do\ncase $line in\ncapture*)\n{answerCapture}\n;;\n*) printf '\\nclock playing 7 116\\n';;\nesac\ndone\n";
        var game = new FakeGame(
            string.Empty,
            string.Empty,
            string.Empty,
            play);
        var png = new byte[Png.GetLength(3, 2)];
        _ = Png.Write(new byte[3 * 2 * 4], 3, 2, false, png);
        File.WriteAllBytes(Path.Combine(game.FolderPath, "frame.png"), png);
        SetText(ref _run.BuildAssetyardCommand, game.BuildAssetyardCommand);
        SetText(ref _run.CookCommand, game.CookCommand);
        SetText(ref _run.BuildCommand, game.BuildCommand);
        GameRunFunctions.Start(
            ref _run,
            game.Project,
            true);
        UpdateUntil(run => run.CanCapture);
        return game;
    }

    private void Capture()
    {
        FrameCaptureFunctions.Capture(ref _capture, ref _run);
        Assert.Equal(FrameCaptureStatus.Waiting, _capture.Status);
        var start = Stopwatch.GetTimestamp();
        while (_capture.Status == FrameCaptureStatus.Waiting)
        {
            Update(start);
        }
    }

    private void UpdateUntil(Func<GameRun, bool> isDone)
    {
        var start = Stopwatch.GetTimestamp();
        while (!isDone(_run))
        {
            Update(start);
        }
    }

    private void Update(long start)
    {
        Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
        System.Threading.Thread.Sleep(1);
        GameRunFunctions.Update(ref _run);
        FrameCaptureFunctions.Update(ref _capture, ref _run);
    }

    private static void SetText(ref MemoryBlock block, ReadOnlySpan<byte> text)
    {
        Memory.Allocator.Free(block);
        block = Memory.Allocator.Allocate(text.Length);
        text.CopyTo(block.Bytes);
    }
}
