// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class StudioConnectionTests : IDisposable
{
    private StepClock _clock = new(60);

    public StudioConnectionTests()
    {
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        StudioConnection.Shutdown();
        SetRecording(false, false);
        Multiplayer.IsClient = false;
        Input.Shutdown();
    }

    [Theory]
    [InlineData(InputEventType.KeyDown)]
    [InlineData(InputEventType.MouseButtonDown)]
    [InlineData(InputEventType.MouseMove)]
    [InlineData(InputEventType.MouseWheel)]
    [InlineData(InputEventType.Text)]
    [InlineData(InputEventType.TextCommand)]
    [InlineData(InputEventType.GamepadButtonDown)]
    [InlineData(InputEventType.GamepadStickMove)]
    [InlineData(InputEventType.GamepadRemoved)]
    [InlineData(InputEventType.GamepadAdded)]
    public void WhenStudioSendsAnEvent_ThenTheGameGetsTheSameOne(InputEventType type)
    {
        Assert.False(Input.Initialize().IsError);
        var sent = new InputEvent
        {
            Type = type,
            Key = type == InputEventType.KeyDown ? Key.W : Key.None,
            MouseButton = type == InputEventType.MouseButtonDown ? MouseButton.Right : MouseButton.None,
            MousePosition = new Vector2(12.5f, 7),
            MouseMovement = type == InputEventType.MouseMove ? new Vector2(-3, 0.25f) : Vector2.Zero,
            MouseWheel = type == InputEventType.MouseWheel ? new Vector2(0, -1.5f) : Vector2.Zero,
            Character = type == InputEventType.Text ? 'é' : 0,
            TextCommand = type == InputEventType.TextCommand ? InputTextCommand.Copy : InputTextCommand.None,
            Gamepad = type >= InputEventType.GamepadButtonDown ? 3 : 0,
            GamepadButton = type == InputEventType.GamepadButtonDown ? GamepadButton.Menu : GamepadButton.None,
            GamepadStick = type == InputEventType.GamepadStickMove ? GamepadStick.Right : GamepadStick.None,
            StickPosition = type == InputEventType.GamepadStickMove ? new Vector2(0.1f, -0.7f) : Vector2.Zero
        };

        Assert.True(StudioConnection.TryObeyNow(GetRequest(sent).AsSpan()));

        Assert.Equal([sent], TakeEvents());
    }

    [Fact]
    public void WhenStudioSendsAnyKeyOrMouseButton_ThenTheGameGetsIt()
    {
        Assert.False(Input.Initialize().IsError);
        var keys = Enum.GetValues<Key>().Where(static key => key != Key.None);
        var buttons = Enum.GetValues<MouseButton>().Where(static button => button != MouseButton.None);
        InputEvent[] sent =
        [
            .. keys.Select(static key => new InputEvent
            {
                Type = InputEventType.KeyDown,
                Key = key
            }),
            .. buttons.Select(static button => new InputEvent
            {
                Type = InputEventType.MouseButtonDown,
                MouseButton = button
            })
        ];

        var received = new List<InputEvent>();
        foreach (var inputEvent in sent)
        {
            Assert.True(StudioConnection.TryObeyNow(GetRequest(inputEvent).AsSpan()));
            received.AddRange(TakeEvents());
        }

        Assert.Equal(sent, received);
    }

    [Fact]
    public void GivenHeldButtons_WhenStudioTakesControlBack_ThenTheGameLetsGoOfThem()
    {
        Assert.False(Input.Initialize().IsError);
        Input.SetKey(Key.W, true);
        Input.SetMouseButton(MouseButton.Left, true);
        _ = TakeEvents();

        Assert.True(StudioConnection.TryObeyNow("release"u8));

        Assert.Equal([InputEventType.KeyUp, InputEventType.MouseButtonUp], TakeEvents().Select(static inputEvent => inputEvent.Type));
    }

    [Theory]
    [InlineData("clock")]
    [InlineData("pause")]
    [InlineData("")]
    [InlineData("1 KeyDown Nothing")]
    [InlineData("1 Time 0.5")]
    public void WhenALineIsNoEvent_ThenItIsLeftForTheClock(string request)
    {
        Assert.False(Input.Initialize().IsError);

        Assert.False(StudioConnection.TryObeyNow(System.Text.Encoding.UTF8.GetBytes(request).AsSpan()));

        Assert.Empty(TakeEvents());
    }

    [Fact]
    public void WhenAPauseIsAsked_ThenTheClockIsPaused()
    {
        Assert.True(StudioConnection.TryObey("pause"u8, ref _clock));

        Assert.True(_clock.IsPaused);
        Assert.Equal("\nclock paused 0 0\n", GetAnswer());
    }

    [Fact]
    public void GivenAPausedClock_WhenAResumeIsAsked_ThenItRuns()
    {
        _clock.IsPaused = true;

        Assert.True(StudioConnection.TryObey("resume"u8, ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.Equal("\nclock playing 0 0\n", GetAnswer());
    }

    [Fact]
    public void WhenAStepIsAsked_ThenTheClockIsPausedAfterOneStep()
    {
        Assert.True(StudioConnection.TryObey("step"u8, ref _clock));

        Assert.True(_clock.TryStep());
        Assert.False(_clock.TryStep());
        Assert.Equal("\nclock paused 1 16\n", GetAnswer());
    }

    [Fact]
    public void WhenTheClockIsAsked_ThenItIsAnsweredAndDoesNotChange()
    {
        _clock.GoTo(3705);

        Assert.True(StudioConnection.TryObey("clock"u8, ref _clock));

        Assert.Equal("\nclock playing 3705 61750\n", GetAnswer());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Pause")]
    [InlineData("pause now")]
    public void WhenSomethingUnknownIsAsked_ThenItIsNotAnswered(string request)
    {
        Assert.False(StudioConnection.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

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

        Assert.True(StudioConnection.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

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

        Assert.True(StudioConnection.TryObey(System.Text.Encoding.UTF8.GetBytes(request).AsSpan(), ref _clock));

        Assert.False(_clock.IsPaused);
        Assert.False(_clock.TryStep());
        Assert.Equal("\nclock playing 0 0\n", GetAnswer());
    }

    private static void SetRecording(bool isRecordingOrReplaying, bool isReplaying)
    {
        Multiplayer.IsRecordingOrReplaying = isRecordingOrReplaying;
        Display.Settings.IsReplaying = isReplaying;
    }

    private static byte[] GetRequest(in InputEvent inputEvent)
    {
        var request = StringBounded.Create(Memory.Allocator, StudioConnection.MaximumEventBytes);
        StudioConnection.WriteEvent(inputEvent, request);
        var line = request.AsUtf8().TrimEnd((byte)'\n').ToArray();
        request.Destroy();
        return line;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenTheConnectionStarts_ThenTheDebugMenuKnowsIfDnaStudioIsTold(bool isStartedByStudio)
    {
        StudioConnection.Initialize(isStartedByStudio);
        var isTold = DevUi.IsStartedByStudio;
        StudioConnection.Shutdown();

        Assert.Equal(isStartedByStudio, isTold);
        Assert.False(DevUi.IsStartedByStudio);
    }

    [Fact]
    public void WhenASnapshotIsTold_ThenItsWholePathIsALineOfItsOwn()
    {
        Assert.False(File.SetGameId("test.studio-connection"u8).IsError);
        var line = StringBounded.Create(Memory.Allocator, StudioConnection.SnapshotLineCapacity);

        var isWritten = StudioConnection.TryWriteSnapshot(line, "snapshots/a_1.txt"u8);

        var text = Utf8Strings.ToString(line);
        line.Destroy();
        Assert.True(isWritten);
        Assert.StartsWith("\nsnapshot ", text, StringComparison.Ordinal);
        Assert.EndsWith("a_1.txt\n", text, StringComparison.Ordinal);
        Assert.True(Path.IsPathFullyQualified(text["\nsnapshot ".Length..^1]));
    }

    [Fact]
    public void GivenAPathThatAPipeCannotTakeAtOnce_WhenASnapshotIsTold_ThenItIsLeftOutWithAWarning()
    {
        LogMessages.Capture();
        Assert.False(File.SetGameId("test.studio-connection"u8).IsError);
        var line = StringBounded.Create(Memory.Allocator, StudioConnection.SnapshotLineCapacity);

        var isWritten = StudioConnection.TryWriteSnapshot(line, Encoding.UTF8.GetBytes(new string('a', 500)).AsSpan());

        var messages = LogMessages.Messages.ToArray();
        LogMessages.Release();
        line.Destroy();
        Assert.False(isWritten);
        _ = Assert.Single(messages);
    }

    private static List<InputEvent> TakeEvents()
    {
        var stack = MemoryStack.Create(Memory.Allocator);
        var events = new List<InputEvent>(Input.TakeEvents(stack).AsSpan().ToArray());
        stack.Destroy();
        return events;
    }

    private string GetAnswer()
    {
        var answer = StringBounded.Create(Memory.Allocator, 128);
        StudioConnection.WriteAnswer(answer, _clock);
        var text = Utf8Strings.ToString(answer);
        answer.Destroy();
        return text;
    }
}
