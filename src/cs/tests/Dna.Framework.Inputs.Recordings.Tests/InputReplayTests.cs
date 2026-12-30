// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class InputReplayTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "dna-replay-" + Guid.NewGuid().ToString("N") + ".txt");
    private InputReplay _replay;
    private TimeSpan _elapsedTime;

    public InputReplayTests()
    {
        Assert.False(Input.Initialize().IsError);
        Input.BeginReplay();
    }

    public void Dispose()
    {
        if (_replay.IsAlive)
        {
            _replay.Destroy();
        }

        Input.Shutdown();
        System.IO.File.Delete(_path);
    }

    [Fact]
    public void WhenAReplayIsMade_ThenItsFirstWidgetIsNewOnce()
    {
        CreateReplay("1 KeyDown W\n3 MouseMoveTo \"A\" > [2]\n5 MouseMoveTo \"B\"\n");

        Assert.Equal("\"A\" > [2]", TakeNewWidget());
        Assert.True(_replay.HasWidget);
        Assert.Null(TakeNewWidget());
    }

    [Fact]
    public void GivenAReplayWithoutWidgets_WhenItIsMade_ThenItHasNoNewWidget()
    {
        CreateReplay("1 KeyDown W\n");

        Assert.Null(TakeNewWidget());
        Assert.False(_replay.HasWidget);
    }

    [Fact]
    public void WhenAFrameMovesToAWidget_ThenTheMouseMovesToItsPosition()
    {
        CreateReplay("1 MouseMove 5 6 0 0\n2 MouseMoveTo \"A\"\n2 MouseButtonDown Left\n");
        Assert.False(ReadFrame(1, null).IsError);
        _ = PollEvents();

        Assert.False(ReadFrame(2, new Vector2(30, 40)).IsError);

        var events = PollEvents();
        Assert.Equal(2, events.Count);
        Assert.Equal(InputEventType.MouseMove, events[0].Type);
        Assert.Equal(new Vector2(30, 40), events[0].MousePosition);
        Assert.Equal(new Vector2(25, 34), events[0].MouseMovement);
        Assert.Equal(new Vector2(30, 40), events[1].MousePosition);
    }

    [Fact]
    public void WhenAFrameMovesToAWidget_ThenTheNextWidgetIsNew()
    {
        CreateReplay("2 MouseMoveTo \"A\"\n4 MouseMoveTo \"B\"\n");
        _ = TakeNewWidget();
        Assert.False(ReadFrame(1, null).IsError);
        Assert.Null(TakeNewWidget());

        Assert.False(ReadFrame(2, Vector2.Zero).IsError);

        Assert.Equal("\"B\"", TakeNewWidget());
    }

    [Fact]
    public void WhenTheLastWidgetWasUsed_ThenThereIsNoWidget()
    {
        CreateReplay("1 MouseMoveTo \"A\"\n2 KeyDown W\n");
        _ = TakeNewWidget();

        Assert.False(ReadFrame(1, Vector2.Zero).IsError);

        Assert.Null(TakeNewWidget());
        Assert.False(_replay.HasWidget);
    }

    [Fact]
    public void GivenAWidgetWithoutAPosition_WhenAFrameMovesToIt_ThenItIsAnError()
    {
        CreateReplay("1 MouseMoveTo \"A\"\n1 MouseButtonDown Left\n");

        var read = ReadFrame(1, null);

        Assert.Equal(ErrorCode.NotFound, read.Error.Code);
        Assert.Empty(PollEvents());
    }

    private void CreateReplay(string text)
    {
        System.IO.File.WriteAllText(_path, text);
        Assert.False(InputReplay.Create(Encoding.UTF8.GetBytes(_path), out _replay).IsError);
    }

    private string? TakeNewWidget()
    {
        return _replay.TryTakeNewWidget(out var names) ? Encoding.UTF8.GetString(names) : null;
    }

    private Result ReadFrame(long frame, Vector2? widgetPosition)
    {
        return _replay.ReadFrame(frame, widgetPosition, ref _elapsedTime);
    }

    private static List<InputEvent> PollEvents()
    {
        Input.BeginFrame();
        var events = new List<InputEvent>();
        while (Input.PollEvent(out var inputEvent))
        {
            events.Add(inputEvent);
        }

        return events;
    }
}
