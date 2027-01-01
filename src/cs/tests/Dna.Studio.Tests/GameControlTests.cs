// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Text;
using bottlenoselabs.Dna.Framework.Tests;
using bottlenoselabs.Dna.Tools;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class GameControlTests : IDisposable
{
    private const int Width = 80;
    private const int Height = 40;

    private static readonly TimeSpan MostTime = TimeSpan.FromSeconds(30);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("game control-");
    private GameConnection _connection;
    private GameView _view;
    private ChildProgram _program;

    public GameControlTests()
    {
        TestMemory.InitializeShared();
    }

    public void Dispose()
    {
        _program.Stop();
        _program.Destroy();
        _connection.Destroy();
        _view.Destroy();
        Display.IsMouseKeptInWindow = false;
        Display.MouseArea = default;
        Input.IsTextAlwaysWanted = false;
        Ui.Shutdown();
        Gpu.Shutdown();
        _folder.Delete(true);
    }

    [Fact]
    public void GivenStudioHasControl_WhenAKeyIsPressed_ThenItIsForStudio()
    {
        CreateViewOrSkip();
        StartGame();

        Assert.False(Handle(InputEventType.KeyDown, Key.W));
    }

    [Fact]
    public void GivenNoPicture_WhenControlIsTaken_ThenStudioKeepsIt()
    {
        GameControlFunctions.Take(ref _view);

        Assert.False(_view.Control.IsTaken);
    }

    [Theory]
    [InlineData(Key.LeftShift)]
    [InlineData(Key.RightShift)]
    public void GivenTheGameHasControl_WhenShiftAndEscapeArePressed_ThenStudioHasItAndTheGameLetsGo(Key shift)
    {
        TakeControlOrSkip();

        var isEscapeForGame = Handle(InputEventType.KeyDown, Key.Escape);
        _ = Handle(InputEventType.KeyUp, Key.Escape);
        _ = Handle(InputEventType.KeyDown, shift);
        var isTakenWithShift = _view.Control.IsTaken;
        var isLastForGame = Handle(InputEventType.KeyDown, Key.Escape);

        Assert.Equal((true, true, true), (isEscapeForGame, isTakenWithShift, isLastForGame));
        Assert.False(_view.Control.IsTaken);
        Assert.False(Handle(InputEventType.KeyDown, Key.W));
        Assert.Equal(["1 KeyDown Escape 0 0", "1 KeyUp Escape 0 0", $"1 KeyDown {shift} 0 0", "release"], ReadRequests(4));
    }

    [Fact]
    public void GivenShiftWasLetGo_WhenEscapeIsPressed_ThenTheGameKeepsControl()
    {
        TakeControlOrSkip();
        _ = Handle(InputEventType.KeyDown, Key.LeftShift);
        _ = Handle(InputEventType.KeyUp, Key.LeftShift);

        _ = Handle(InputEventType.KeyDown, Key.Escape);

        Assert.True(_view.Control.IsTaken);
    }

    [Fact]
    public void GivenControlWasGivenBackAndTaken_WhenOnlyEscapeIsPressed_ThenTheGameKeepsControl()
    {
        TakeControlOrSkip();
        _ = Handle(InputEventType.KeyDown, Key.LeftShift);
        _ = Handle(InputEventType.KeyDown, Key.Escape);
        _ = Handle(InputEventType.KeyUp, Key.Escape);
        _ = Handle(InputEventType.KeyUp, Key.LeftShift);
        GameControlFunctions.Take(ref _view);

        _ = Handle(InputEventType.KeyDown, Key.Escape);

        Assert.True(_view.Control.IsTaken);
    }

    [Fact]
    public void GivenShiftIsHeldBeforeControlIsTaken_WhenEscapeIsPressed_ThenStudioHasControl()
    {
        CreateViewOrSkip();
        StartGame();
        _ = Handle(InputEventType.KeyDown, Key.LeftShift);
        GameControlFunctions.Take(ref _view);

        _ = Handle(InputEventType.KeyDown, Key.Escape);

        Assert.False(_view.Control.IsTaken);
    }

    [Fact]
    public void GivenAKeyAndAButtonHeldInStudio_WhenTheyAreLetGoInTheGame_ThenStudioLetsGoToo()
    {
        TakeControlOrSkip();
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        Ui.State.IsLeftAltDown = true;
        Ui.State.IsMouseDown = true;
        var button = new InputEvent
        {
            Type = InputEventType.MouseButtonUp,
            MouseButton = MouseButton.Left
        };

        var isKeyForGame = Handle(InputEventType.KeyUp, Key.LeftAlt);
        var isButtonForGame = GameControlFunctions.TryHandle(ref _view, _program, button);

        Assert.Equal((true, true), (isKeyForGame, isButtonForGame));
        Assert.Equal((false, false), (Ui.State.IsLeftAltDown, Ui.State.IsMouseDown));
    }

    [Theory]
    [InlineData(100, 50, 0, 0)]
    [InlineData(120, 60, 40, 20)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1000, 1000, 79, 39)]
    public void GivenAPictureAtHalfItsSize_WhenTheMouseMoves_ThenTheGameGetsItsOwnPixels(
        float x,
        float y,
        float gameX,
        float gameY)
    {
        TakeControlOrSkip();
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = new Vector2(x, y),
            MouseMovement = new Vector2(3, -1)
        };

        var converted = GameControlFunctions.ConvertToPicture(_view, move);

        Assert.Equal(new Vector2(gameX, gameY), converted.MousePosition);
        Assert.Equal(new Vector2(6, -2), converted.MouseMovement);
    }

    [Fact]
    public void GivenTheGameHasControl_WhenTheMouseMoves_ThenTheGameIsSentItsOwnPixels()
    {
        TakeControlOrSkip();
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = new Vector2(120, 60),
            MouseMovement = new Vector2(3, -1)
        };

        _ = GameControlFunctions.TryHandle(ref _view, _program, move);

        Assert.Equal(["1 MouseMove 40 20 6 -2"], ReadRequests(1));
    }

    [Fact]
    public void GivenAPictureWithoutASize_WhenTheMouseMoves_ThenItsPositionIsInTheGame()
    {
        TakeControlOrSkip();
        _view.Control.Picture = default;
        var move = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = Vector2.Zero,
            MouseMovement = new Vector2(1, 0)
        };

        var converted = GameControlFunctions.ConvertToPicture(_view, move);

        Assert.Equal((Vector2.Zero, new Vector2(Width, 0)), (converted.MousePosition, converted.MouseMovement));
    }

    [Fact]
    public void GivenAnEventThatCouldNotBeSent_WhenTheGameReadsAgain_ThenItLetsGoBeforeItGetsMore()
    {
        TakeControlOrSkip();
        var move = new InputEvent
        {
            Type = InputEventType.KeyUp,
            Key = Key.W
        };

        var isForGame = GameControlFunctions.TryHandle(ref _view, default, move);
        var isReleaseDue = _view.Control.IsReleaseDue;
        _ = Handle(InputEventType.KeyDown, Key.A);
        GameControlFunctions.Update(ref _view, _program);
        _ = Handle(InputEventType.KeyDown, Key.D);

        Assert.True(isForGame);
        Assert.True(isReleaseDue);
        Assert.Equal(["release", "1 KeyDown D 0 0"], ReadRequests(2));
    }

    [Fact]
    public void WhenControlIsTakenAndGivenBack_ThenThePointerAndTheTextFollow()
    {
        TakeControlOrSkip();
        Assert.True(GameConnectionFunctions.TryReadTyping(ref _view, "typing 1"u8));

        GameControlFunctions.Update(ref _view, _program);
        var taken = (Display.IsMouseKeptInWindow, Input.IsTextAlwaysWanted, Display.MouseArea.Size);
        GameControlFunctions.GiveBack(ref _view, _program);
        GameControlFunctions.Update(ref _view, _program);

        Assert.Equal((true, true, new Vector2(40, 20)), taken);
        Assert.Equal((false, false, Vector2.Zero), (Display.IsMouseKeptInWindow, Input.IsTextAlwaysWanted, Display.MouseArea.Size));
    }

    [Fact]
    public void GivenTheGameHasControl_WhenTheGameEnds_ThenStudioHasThePointerAndTheKeys()
    {
        TakeControlOrSkip();
        Assert.True(GameConnectionFunctions.TryReadTyping(ref _view, "typing 1"u8));
        GameControlFunctions.Update(ref _view, _program);

        _view.Destroy();
        GameControlFunctions.Update(ref _view, _program);

        Assert.False(Handle(InputEventType.KeyDown, Key.W));
        Assert.Equal((false, false, Vector2.Zero), (Display.IsMouseKeptInWindow, Input.IsTextAlwaysWanted, Display.MouseArea.Size));
    }

    [Fact]
    public void WhenTheGameSaysThatItWantsText_ThenItIsKnownUntilItSaysOtherwise()
    {
        CreateViewOrSkip();
        var options = new ChildProgramOptions { IsOutputRead = true };
        _program = ChildProgram.Create("sh\n-c\necho typing 1; read line; read line; echo typing 0; read line"u8, options).Value;
        _connection = GameConnection.Create();

        UpdateUntilTypingIs(true);
        Assert.False(_program.WriteInput("next\n"u8).IsError);
        UpdateUntilTypingIs(false);

        Assert.False(_view.Control.IsTyping);
    }

    [Theory]
    [InlineData("typing 1", true, true)]
    [InlineData("typing 0", true, false)]
    [InlineData("typing", false, false)]
    [InlineData("typing 12", false, false)]
    public void WhenALineSaysWhetherTheGameWantsText_ThenItIsKnown(
        string line,
        bool isRead,
        bool isTyping)
    {
        CreateViewOrSkip();

        Assert.Equal(isRead, GameConnectionFunctions.TryReadTyping(ref _view, Encoding.UTF8.GetBytes(line).AsSpan()));

        Assert.Equal(isTyping, _view.Control.IsTyping);
    }

    [Fact]
    public void WhenThePictureIsClicked_ThenTheGameIsToldWhereInItsOwnPixels()
    {
        TakeControlOrSkip();

        GameControlFunctions.SendClick(_view, _program, new Vector2(120, 60));

        Assert.Equal(["click 40 20"], ReadRequests(1));
    }

    private bool Handle(InputEventType type, Key key)
    {
        var inputEvent = new InputEvent
        {
            Type = type,
            Key = key
        };
        return GameControlFunctions.TryHandle(ref _view, _program, inputEvent);
    }

    private void UpdateUntilTypingIs(bool isTyping)
    {
        var start = Stopwatch.GetTimestamp();
        while (_view.Control.IsTyping != isTyping)
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < MostTime);
            System.Threading.Thread.Sleep(1);
            GameConnectionFunctions.Update(
                ref _connection,
                ref _program,
                ref _view,
                default);
        }
    }

    private void TakeControlOrSkip()
    {
        CreateViewOrSkip();
        StartGame();
        _view.ShownFrame = 1;
        _view.Control.Picture = new DisplayArea
        {
            Position = new Vector2(100, 50),
            Size = new Vector2(Width / 2, Height / 2)
        };
        GameControlFunctions.Take(ref _view);
        Assert.True(_view.Control.IsTaken);
    }

    private void CreateViewOrSkip()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "Textures are only shared between programs on a Mac.");
        var initialized = Gpu.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(GpuSharedTextures.Create(Width, Height, out _view.Textures).IsError);
    }

    private void StartGame()
    {
        var options = new ChildProgramOptions { IsOutputRead = true };
        var command = $"sh\n-c\ncd '{_folder.FullName}'; while read line; do echo $line >> requests; done";
        _program = ChildProgram.Create(Encoding.UTF8.GetBytes(command), options).Value;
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
