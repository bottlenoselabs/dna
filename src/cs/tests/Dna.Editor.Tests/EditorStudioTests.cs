// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests;

[Collection(nameof(EditorPlugin))]
public sealed class EditorStudioTests : IDisposable
{
    private GameClock _clock = new(60);

    public EditorStudioTests()
    {
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        SetRecording(false, false);
        Multiplayer.IsClient = false;
    }

    [Fact]
    public void WhenAPauseIsAsked_ThenTheClockIsPaused()
    {
        Assert.True(EditorPlugin.TryObey("pause"u8, ref _clock));

        Assert.True(_clock.IsPaused);
        Assert.Equal("\nclock paused 0 0\n", GetAnswer());
    }

    [Fact]
    public void GivenAPausedClock_WhenAResumeIsAsked_ThenItRuns()
    {
        _clock.IsPaused = true;

        Assert.True(EditorPlugin.TryObey("resume"u8, ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.Equal("\nclock playing 0 0\n", GetAnswer());
    }

    [Fact]
    public void WhenAStepIsAsked_ThenTheClockIsPausedAfterOneStep()
    {
        Assert.True(EditorPlugin.TryObey("step"u8, ref _clock));

        Assert.True(_clock.TryStep());
        Assert.False(_clock.TryStep());
        Assert.Equal("\nclock paused 1 16\n", GetAnswer());
    }

    [Fact]
    public void WhenTheClockIsAsked_ThenItIsAnsweredAndDoesNotChange()
    {
        _clock.GoTo(3705);

        Assert.True(EditorPlugin.TryObey("clock"u8, ref _clock));

        Assert.Equal("\nclock playing 3705 61750\n", GetAnswer());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Pause")]
    [InlineData("pause now")]
    public void WhenSomethingUnknownIsAsked_ThenItIsNotAnswered(string request)
    {
        Assert.False(EditorPlugin.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
    }

    [Theory]
    [InlineData("pause", false, "recording")]
    [InlineData("step", false, "recording")]
    [InlineData("pause", true, "replaying")]
    [InlineData("step", true, "replaying")]
    public void GivenARecordingOrAReplay_WhenAPauseOrAStepIsAsked_ThenTheClockGoesOn(
        string request,
        bool isReplaying,
        string state)
    {
        SetRecording(true, isReplaying);

        Assert.True(EditorPlugin.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.False(_clock.TryStep());
        Assert.Equal($"\nclock {state} 0 0\n", GetAnswer());
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("step")]
    public void GivenAClient_WhenAPauseOrAStepIsAsked_ThenTheClockGoesOn(string request)
    {
        Multiplayer.IsClient = true;

        Assert.True(EditorPlugin.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.False(_clock.TryStep());
        Assert.Equal("\nclock playing 0 0\n", GetAnswer());
    }

    private static unsafe void SetRecording(bool isRecordingOrReplaying, bool isReplaying)
    {
        _ = App.IsReplaying;
        ref var state = ref *Memory.GetSharedState<AppSharedState>("App"u8, out _);
        state.IsRecordingOrReplaying = isRecordingOrReplaying;
        state.IsReplaying = isReplaying;
    }

    private string GetAnswer()
    {
        var answer = StringBounded.Create(Memory.Allocator, 128);
        EditorPlugin.WriteAnswer(answer, _clock);
        var text = Utf8Strings.ToString(answer);
        answer.Destroy();
        return text;
    }
}
