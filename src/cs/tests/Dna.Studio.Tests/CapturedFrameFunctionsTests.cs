// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Studio.Widgets;
using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class CapturedFrameFunctionsTests : IDisposable
{
    private const int Width = 8;
    private const int Height = 6;
    private const int BytesPerPixel = 4;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("captured frame-");
    private CapturedFrame _frame;
    private GameRun _run;

    public CapturedFrameFunctionsTests()
    {
        TestMemory.InitializeShared();
        _run = GameRun.Create();
    }

    public void Dispose()
    {
        CapturedFrameFunctions.Destroy(ref _frame);
        _run.Step = GameRunStep.None;
        _run.Destroy();
        Gpu.Shutdown();
        _folder.Delete(true);
    }

    [Fact]
    public void WhenAFrameIsCaptured_ThenItIsWhatIsShownAndTheGamePausesAndLetsGo()
    {
        StartGameOrSkip();
        _run.Connection.State = GameClockState.Playing;
        GameControlFunctions.Take(ref _run.View);
        _frame.IsCaptureAsked = true;

        var isCaptured = CapturedFrameFunctions.Update(ref _frame, ref _run);

        Assert.True(isCaptured);
        Assert.False(_frame.IsCaptureAsked);
        Assert.Equal((Width, Height), (_frame.Picture.Width, _frame.Picture.Height));
        Assert.Equal(ReadPixels(_run.View.Shown), ReadPixels(_frame.Picture));
        Assert.Equal(WritePng(ReadPixels(_run.View.Shown), Width, Height), _frame.Png.Bytes.ToArray());
        Assert.Equal("ArenaOS", Encoding.UTF8.GetString(_frame.GameName.AsUtf8()));
        Assert.NotEqual(default, _frame.Time);
        Assert.False(_run.View.Control.IsTaken);
        Assert.Equal(["pause", "release"], ReadRequests(2));
    }

    [Fact]
    public void GivenACapturedFrame_WhenAnotherTextureIsShown_ThenTheFrameStaysTheSame()
    {
        StartGameOrSkip();
        Capture();
        var before = ReadPixels(_frame.Picture);

        Clear(_run.View.Shown, new Color(0, 255, 0));

        Assert.NotEqual(before, ReadPixels(_run.View.Shown));
        Assert.Equal(before, ReadPixels(_frame.Picture));
    }

    [Fact]
    public void GivenAPausedGame_WhenAFrameIsCaptured_ThenTheGameIsNotAskedAgain()
    {
        StartGameOrSkip();
        _run.Connection.State = GameClockState.Paused;

        Capture();
        Assert.False(_run.Program.WriteInput("end\n"u8).IsError);

        Assert.Equal(["end"], ReadRequests(1));
    }

    [Fact]
    public void GivenACapturedFrame_WhenTheGameEnds_ThenTheFrameStaysUntilItIsRemoved()
    {
        StartGameOrSkip();
        Capture();
        _run.View.Destroy();

        _frame.IsCaptureAsked = true;
        var isCaptured = CapturedFrameFunctions.Update(ref _frame, ref _run);
        var isKept = _frame.Picture.IsAlive;
        _frame.IsRemoveAsked = true;
        _ = CapturedFrameFunctions.Update(ref _frame, ref _run);

        Assert.Equal((false, true), (isCaptured, isKept));
        Assert.False(_frame.Picture.IsAlive);
        Assert.True(_frame.Png.IsEmpty);
    }

    [Theory]
    [InlineData(3136, 200, 1568, 100)]
    [InlineData(100, 1600, 98, 1568)]
    [InlineData(1568, 2, 1568, 2)]
    [InlineData(4000, 1, 1568, 1)]
    public void WhenALargeFrameIsCaptured_ThenItIsShrunkToWhatClaudeTakes(
        int width,
        int height,
        int expectedWidth,
        int expectedHeight)
    {
        StartGameOrSkip(width, height);

        Capture();

        var pixels = Enumerable.Repeat(new byte[] { 0, 188, 255, 255 }, expectedWidth * expectedHeight).SelectMany(static pixel => pixel);
        Assert.Equal((expectedWidth, expectedHeight), (_frame.Picture.Width, _frame.Picture.Height));
        Assert.Equal(WritePng([.. pixels], expectedWidth, expectedHeight), _frame.Png.Bytes.ToArray());
    }

    [Fact]
    public void GivenAGameWithALongName_WhenItsFrameIsCaptured_ThenTheNameIsWhole()
    {
        StartGameOrSkip();
        var name = new string('a', StringInline.MaximumLength + 1);
        _run.Project.Clear();
        _ = _run.Project.Append(Encoding.UTF8.GetBytes($"games/{name}/{name}.csproj"));

        Capture();

        Assert.Equal(name, Encoding.UTF8.GetString(_frame.GameName.AsUtf8()));
    }

    [Fact]
    public void GivenACapturedFrame_WhenItIsRetaken_ThenTheOldPictureIsDestroyed()
    {
        StartGameOrSkip();
        Capture();
        var old = _frame.Picture;

        Capture();

        Assert.False(old.IsAlive);
        Assert.True(_frame.Picture.IsAlive);
    }

    [Fact]
    public void GivenACapturedFrame_WhenItIsRemovedAndAnotherIsAskedForAtOnce_ThenTheNewOneStays()
    {
        StartGameOrSkip();
        Capture();
        var old = _frame.Picture;
        _frame.IsRemoveAsked = true;

        Capture();

        Assert.False(old.IsAlive);
        Assert.True(_frame.Picture.IsAlive);
        Assert.False(_frame.IsRemoveAsked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAFrameThatAMenuAskedFor_WhenTheAssistantIsShown_ThenItIsStillAskedFor(bool hasPicture)
    {
        StartGameOrSkip();
        if (hasPicture)
        {
            Capture();
        }

        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
        var chat = Chat.Create();
        chat.Frame = _frame;
        chat.Frame.IsCaptureAsked = true;
        chat.Frame.IsRemoveAsked = true;
        var panels = PanelPlaces.Create();
        panels.Assistant.Dock = StudioUiDock.None;
        Ui.BeginFrame(
            400,
            600,
            1,
            TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60));
        StudioUi.BeginFrame();

        var isShown = panels.BeginWindow(Panel.Assistant);
        ChatPanel.Show(ref chat, _run);
        StudioUi.EndWindow();

        var frame = chat.Frame;
        chat.Frame = default;
        chat.Destroy();
        StudioUi.Shutdown();
        Ui.Shutdown();
        Assert.True(isShown);
        Assert.True(frame.IsCaptureAsked);
        Assert.True(frame.IsRemoveAsked);
    }

    [Fact]
    public void GivenAClosedAssistant_WhenAFrameIsCaptured_ThenItOpens()
    {
        StartGameOrSkip();
        var workspace = Workspace.Create();
        workspace.GameRun.Destroy();
        workspace.GameRun = _run;
        workspace.Panels.Assistant.IsOpen = false;
        workspace.Chat.Frame.IsCaptureAsked = true;

        workspace.Update();

        var isOpen = workspace.Panels.Assistant.IsOpen;
        _run = workspace.GameRun;
        workspace.GameRun = default;
        workspace.Destroy();
        Assert.True(isOpen);
    }

    [Theory]
    [InlineData(InputEventType.KeyDown, Key.F1, true)]
    [InlineData(InputEventType.KeyUp, Key.F1, false)]
    [InlineData(InputEventType.KeyDown, Key.F2, false)]
    public void GivenAShownGame_WhenAKeyComes_ThenOnlyF1CapturesItsFrame(
        InputEventType type,
        Key key,
        bool isCapture)
    {
        StartGameOrSkip();

        Assert.Equal(isCapture, Handle(type, key));

        Assert.Equal(isCapture, _frame.IsCaptureAsked);
    }

    [Fact]
    public void GivenNoShownGame_WhenF1IsPressed_ThenNothingIsCaptured()
    {
        Assert.False(Handle(InputEventType.KeyDown, Key.F1));

        Assert.False(_frame.IsCaptureAsked);
    }

    private static byte[] ReadPixels(GpuTexture texture)
    {
        var pixels = new byte[Width * Height * BytesPerPixel];
        texture.ReadPixels(pixels);
        return pixels;
    }

    private static byte[] WritePng(
        byte[] pixels,
        int width,
        int height)
    {
        var png = new byte[Png.GetMostBytes(width, height)];
        var length = Png.Write(
            pixels,
            width,
            height,
            true,
            png);
        return png[..length];
    }

    private static void Clear(GpuTexture texture, Color color)
    {
        var commandPool = Gpu.CreateCommandPool().Value;
        var completion = Gpu.CreateTimeline().Value;
        var commands = commandPool.Begin();
        var renderPass = new GpuRenderPass
        {
            ColorTarget = texture,
            ClearColor = color
        };
        commands.BeginRenderPass(renderPass);
        commands.EndRenderPass();
        commands.End();
        Gpu.Submit(commands, completion, 1);
        completion.Wait(1);
        completion.Destroy();
        commandPool.Destroy();
    }

    private bool Handle(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return CapturedFrameFunctions.TryHandle(ref _frame, _run, inputEvent);
    }

    private void Capture()
    {
        _frame.IsCaptureAsked = true;
        Assert.True(CapturedFrameFunctions.Update(ref _frame, ref _run));
    }

    private void StartGameOrSkip(int width = Width, int height = Height)
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Textures are only shared between programs on a Mac.");
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.SkipUnless(GpuSharedTextures.IsSupported, "Textures are only shared between programs with Metal.");
        Assert.False(GpuSharedTextures.Create(width, height, out _run.View.Textures).IsError);
        _run.View.ShownFrame = 1;
        Clear(_run.View.Shown, new Color(255, 188, 0));
        var options = new ChildProgramOptions { IsOutputRead = true };
        var command = $"sh\n-c\ncd '{_folder.FullName}'; while read line; do echo $line >> requests; done";
        _run.Program = ChildProgram.Create(Encoding.UTF8.GetBytes(command), options).Value;
        _run.Connection = GameConnection.Create();
        _run.Step = GameRunStep.Playing;
        _ = _run.Project.Append("games/ArenaOS/ArenaOS.csproj"u8);
    }

    private string[] ReadRequests(int count)
    {
        var path = Path.Combine(_folder.FullName, "requests");
        var start = Stopwatch.GetTimestamp();
        while (!System.IO.File.Exists(path) || System.IO.File.ReadAllLines(path).Length < count)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
        }

        return System.IO.File.ReadAllLines(path);
    }
}
