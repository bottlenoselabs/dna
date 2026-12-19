# Game

`Game.Run` starts what a game needs in the right order, runs the game, and stops everything when it's done. In `Program.cs`:

```csharp
var gameOptions = new GameOptions
{
    Title = "My game"u8,
    Width = 1280,
    Height = 720
};
return Game.Run<MyGame>(gameOptions);
```

`MyGame` is a struct that implements `IGame`. Its `Run` makes what the game needs, and has the loop that runs its frames:

```csharp
internal struct MyGame : IGame
{
    public static int Run()
    {
        var clearColor = new Vector4(0.1f, 0.1f, 0.12f, 1);
        while (Game.BeginFrame(out var frame))
        {
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                var commands = frame.Commands;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = clearColor
                };
                commands.BeginRenderPass(renderPass);
                commands.EndRenderPass();
            }

            frame.End();
        }

        return 0;
    }
}
```

- `Game.Run` initializes DNA Framework with `Modules.Initialize`: the memory, the [jobs](11-jobs.md), the [input](02-input.md), the display, which opens the window, and the GPU, in that order. If one of them fails, it shuts down the ones before it, [logs](07-logging.md) why, and returns 1. Set the memory's budgets with `GameOptions.Memory`.
- When the game's `Run` returns, `Game.Run` waits for the GPU, destroys the GPU objects that are left, shuts everything down in the opposite order, and returns the same number. It's the program's exit code, where 0 means that all went well.
- `BeginFrame` waits until the GPU is at most one frame behind, frees the last frame's [frame memory](#frame-memory), updates the [input](02-input.md), and gives the next frame. It returns `false` when the player closes the window or quits.
- `TryGetRenderTarget` gives the texture to draw to. It returns `false` while the player can't see the window, such as when it's minimized or covered. See [While the window is hidden](#while-the-window-is-hidden). `Commands` can still be used, for work that doesn't draw to the window.
- `ElapsedTime` is how long it's been since the last frame. See [Time](03-time.md) to move the game with it.
- `End` sends the frame to the GPU and shows it. Each `BeginFrame` that returns `true` needs an `End`, also before a `continue`. Without one, the frame isn't shown.

## Its version

A game's version is MSBuild's `Version`, in its project file, which you raise by hand, such as at each milestone:

```xml
<Version>0.1.0</Version>
```

When it's built, the commit's date and the start of its hash are added, as `0.1.0+2026.12.19.4cc74ea9`. Every computer that builds the same commit gets the same version, and builds of one `Version` stay apart. Without Git, such as from a download of the source, it's `0.1.0`. The game reads it as `GameBuild.Version`, which DNA writes into its namespace before it's compiled, as UTF-8 text. planetOS shows it in the bottom-right corner, so that every picture of the game says which build it is.

To read it from the command line:

```bash
dotnet msbuild games/MyGame -t:GameVersion -getProperty:GameVersion
```

## The game's thread

Call `Game.Run` on the thread that the program starts on, the main thread, because macOS only allows windows there. The main thread then handles the window's events, and the game's `Run` gets a thread of its own. So the game goes on while the player moves or resizes the window, when macOS and Windows keep the main thread to themselves. The picture gets the window's new size in the next frame.

Begin and end frames on the game's thread. The window is `Display.Window`. Any thread can read its `IsVisible` and `IsCloseRequested`.

## While the window is hidden

When the player minimizes the window, or covers it on macOS, the game slows down to about 10 frames each second, so it uses little of the computer, and macOS or Windows can slow it down further. A game that has to go on, such as while it's connected to other players, can ask for that, and stop asking when it no longer needs it:

```csharp
Game.IsRunningWhileHidden = true;
```

Then it runs at about 60 frames each second while hidden, and macOS and Windows don't slow it down. The computer can still go to sleep.

## Without a window

A test or a tool can run a game without a window:

```csharp
var gameOptions = new GameOptions
{
    HasWindow = false,
    Width = 1280,
    Height = 720
};
return Game.Run<MyGame>(gameOptions);
```

- The game draws to textures instead, of `Width` by `Height` pixels. `TryGetRenderTarget` always returns `true`.
- To look at a picture, call `GpuDevice.WaitIdle` after the frame's `End`, then `ReadPixels` on its render target. Do that before the next frames, because they draw over it.
- Frames don't wait for a display, so the game runs as fast as the computer can. `ElapsedTime` is still the real time, unless the options set a [frame time](#runs-that-repeat).
- There's no thread for the game: its `Run` is called on the thread that calls `Game.Run`, which can be any thread.
- Nobody can close the window, so the game has to end by itself, after a [number of frames](#runs-that-repeat), or when it's [stopped with Ctrl+C](#stopping-with-ctrlc). There's no keyboard or mouse either, but [fake input](02-input.md#fake-input) works.
- `Display.Window` isn't alive, and `Game.IsRunningWhileHidden` does nothing.

It still needs a GPU, unless the game is [built without one](08-gpu.md#where-it-runs).

## Runs that repeat

A test or a tool can choose how long each frame takes, and how many frames the game runs. What tests, CI and AI tools use to drive and watch a run is in `GameOptions.Automation`:

```csharp
var gameOptions = new GameOptions
{
    HasWindow = false,
    Width = 1280,
    Height = 720,
    Automation = new GameAutomationOptions
    {
        FrameTime = TimeSpan.FromSeconds(1.0 / 60),
        FrameCount = 600
    }
};
return Game.Run<MyGame>(gameOptions);
```

- With `FrameTime`, every frame's `ElapsedTime` is that time, the first one too, however long the frame really takes. A game that moves with a [`GameClock`](03-time.md) then plays the same each time, given the same [input](02-input.md#fake-input) and random numbers.
- Frames still wait for a window's display. Without a window, they run as fast as the computer can, so 600 frames of a sixtieth of a second take much less than 10 seconds.
- With `FrameCount`, `BeginFrame` returns `false` after that many frames, as it does when the player closes the window. The game then ends as usual.
- Both are 0 by default: real time, and no limit. Below 0, the game doesn't start.

Every game also reads them from its command line, so a test, CI or a tool can run any game this way without changing it:

```bash
./MyGame --no-window --frame-count 600 --frame-time 0.0166667
```

- `--no-window` runs the game [without a window](#without-a-window), at the size of `GameOptions.Width` and `Height`.
- `--frame-count` is the number of frames to run, as `FrameCount`.
- `--frame-time` is each frame's time in seconds, as `FrameTime`, such as `0.0166667` for a sixtieth of a second. Digits after the seventh decimal place are left out.
- `--record-input` and `--replay-input` [record or replay the input](02-input.md#recording-and-replaying), in a file. A replay also [checks that the game plays the same](02-input.md#checking-that-a-replay-plays-the-same).
- `--picture-folder` and `--picture-interval` [write pictures of the frames](#pictures-of-the-frames).
- Each one is named after its option in `GameOptions.Automation`, in lower case with dashes, such as `FrameCount` and `--frame-count`. They win over the options, and each one can also be written as `--frame-count=600`. A value that isn't a number of 0 or more stops the game before it starts, with an error. The game can use the command line's other arguments as it likes.

## Pictures of the frames

A game without a window can write pictures of its frames, so that a person, a test or an AI tool can look at a run afterwards:

```bash
./MyGame --no-window --frame-count 600 --frame-time 0.0166667 --picture-folder pictures --picture-interval 60
```

- `--picture-folder` is the folder, which is made if it isn't there, relative to the folder that the game is started in. `--picture-interval` writes every Nth frame, here frames 60, 120 and so on up to 600. Without it, every frame gets a picture.
- `GameOptions.Automation.PictureFolder` and `PictureInterval` do the same, and the command line wins over them.
- Each picture is a PNG named by its frame, counted from 1, such as `pictures/000060.png`. It's the frame as the player would see it, without transparency, at `GameOptions.Width` by `Height`. It isn't compressed, so 1280 by 720 is about 2.8 MB.
- The game waits for the GPU to finish each frame that gets a picture, so that frame takes longer. With a [frame time](#runs-that-repeat), the game plays the same either way.
- Pictures are only written by a game without a window that has a GPU. With a window, whose pictures can't be read back, or [built without a GPU](08-gpu.md#where-it-runs), which draws nothing, the options do nothing, so the same command line works for every build.
- If a picture can't be written, the [log](07-logging.md) says why, and the game goes on without pictures.

## Stopping with Ctrl+C

On macOS and Windows, Ctrl+C in the terminal asks the game to stop, with a window or without one. On macOS, so does `kill` with SIGINT or SIGTERM, which is how CI and other tools end a program. `BeginFrame` then returns `false`, as it does when the player closes the window, so the game ends as usual: it [writes the rest of a recording](02-input.md#recording-and-replaying), frees its memory and returns its exit code. The [log](07-logging.md) says why it stopped.

- A second Ctrl+C, or a second signal, isn't caught, so it ends a game that doesn't stop.
- On Windows, closing the console, logging off and shutting down still end the game at once.
- On Linux, Ctrl+C and signals still end the game at once, without shutting it down ([#51](https://github.com/bottlenoselabs/dna/issues/51)).

## Frame memory

`Memory.Frame` is memory for one frame. There's nothing to free:

```csharp
var visible = Memory.Frame.Allocate<int>(enemies.Count);
```

It's only there until the next `BeginFrame`. `AllocateForNextFrame` keeps it for one frame longer.

## Without `Game`

Tools and tests can initialize all of DNA Framework without a game, with `Modules.Initialize` and `Modules.Shutdown`, or only what they need, such as `Memory` alone. See [Graphics & Compute](08-gpu.md#initializing) for the order. Handle the window's events with `Display.PumpEvents`, on the main thread. `Game.Run` fails if one of them is already initialized.
