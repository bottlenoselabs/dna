# Game

`App.Run` starts what a game needs, runs the game, and stops everything when it's done. In `Program.cs`:

```csharp
var appOptions = new AppOptions
{
    Id = "my-studio.my-game"u8,
    Version = GameBuild.Version,
    Title = "My game"u8,
    Width = 1280,
    Height = 720
};
return App.Run<MyGame>(appOptions);
```

`MyGame` is a struct that implements `IApp`. Its `Run` makes what the game needs, and has the loop that runs its frames:

```csharp
internal struct MyGame : IApp
{
    public static int Run()
    {
        var clearColor = new Color(89, 89, 97);
        while (App.BeginFrame(out var frame))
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

- `App.Run` initializes DNA Framework: the memory, the [workers](11-workers.md), the [input](02-input.md), the display, which opens the window, and the GPU. If one of them fails, it [logs](07-logging.md) why, and returns 1. `AppOptions.Memory` has the [memory's budgets](#memory-budgets).
- When the game's `Run` returns, `App.Run` shuts everything down, and returns the same number. It's the program's exit code, where 0 means that all went well.
- `BeginFrame` gives the next frame. It returns `false` when the player closes the window or quits.
- `TryGetRenderTarget` gives the texture to draw to. It returns `false` while the player can't see the window, such as when it's minimized or covered. In a [replay](02-input.md#recording-and-replaying), it's as in the recording. `Commands` can still be used, for work that doesn't draw to the window.
- `MemoryCpu` is for what the game makes in this frame and uses later in it, such as text. It makes the same collections as a [stack](05-collections.md#arrays-on-a-stack), for the thread that updates or draws the frame, and is emptied when the frame is finished, so nothing in it needs a `Destroy`. What the GPU reads goes in [`MemoryGpu`](08-gpu.md#the-frames-gpu-memory).
- `ElapsedTime` is how long it's been since the last frame. See [Time](03-time.md) to move the game with it.
- `EndUpdate` says that the frame's steps are done, and waits for the [jobs](11-workers.md#jobs) that they left running. `BeginDraw` then starts drawing. A game that schedules no jobs can go without both.
- `Draw` ends the frame too, and [draws it beside the next update](#drawing-beside-the-next-update).
- `End` shows the frame. Each `BeginFrame` that returns `true` needs an `End` or a `Draw`, also before a `continue`.

## Drawing beside the next update

A game that takes long to draw can do so in a job, while its thread goes on with the next frame's update:

```csharp
internal readonly struct DrawBees : IDrawJob
{
    public ArrayFrozen<Bee> Bees { get; init; }

    public void Draw(in DrawFrame frame)
    {
        if (frame.TryGetRenderTarget(out var renderTarget))
        {
            Draw(frame.Commands, renderTarget);
        }
    }
}
```

```csharp
var drawBees = new DrawBees { Bees = CopyBees(frame.MemoryCpu) };
frame.Draw(drawBees);
```

- **Give it a copy of what it draws,** in the frame's `MemoryCpu` or `MemoryGpu`. The next update changes the game meanwhile, so a draw job can't use a `World`. For the `Ui`, give it a [`UiFrameDrawer`](10-ui.md#a-frame), for a `ShapeBatch` a [`ShapeFrameDrawer`](08-gpu.md#shapes), and for DNA Engine 2D a [`WorldFrameDrawer`](16-engine-2d.md#drawing).
- **The frames are drawn one at a time, in order.** `Draw` waits for the last frame's.
- **It helps when both take long.** A frame then takes about as long as the longer of the two, not as both together. `src/cs/examples/Swarm` does it both ways, and shows how long a frame takes. Space switches between them.
- **Call `Gpu.WaitIdle` before you destroy what it draws with.** It waits for the draw job too.
- **Without workers, or in a browser,** the frame is drawn before `Draw` returns. In [DNA Studio](18-studio.md), the next frame waits until it's drawn.

## Its id

`AppOptions.Id` names the [player's folder](06-files.md#the-players-folder). Every game needs one:

- **It's different from every other game's,** so put your own or your studio's name in it, such as `my-studio.my-game`.
- **It has at most 31 characters:** `a` to `z`, `0` to `9`, and between them `.`, `-` and `_`.
- **Don't change it once people play the game.** They'd lose their settings and saved games. The title can change.

## Its version

A game's version is MSBuild's `Version`, in its project file, which you raise by hand:

```xml
<Version>0.1.0</Version>
```

When it's built, the commit's date and the start of its hash are added, as `0.1.0+2026.12.19.4cc74ea9`. Without Git, such as from a download of the source, it's `0.1.0`. The game reads it as `GameBuild.Version`, as UTF-8 text. Give it to `AppOptions.Version`, so that the game's [log files](07-logging.md#where-the-log-goes) have it.

To read it from the command line:

```bash
dotnet msbuild games/MyGame -t:GameVersion -getProperty:GameVersion
```

## The game's thread

Call `App.Run` on the thread that the program starts on, the main thread. The main thread then handles the window's events, and the game's `Run` gets a thread of its own. So the game goes on while the player moves or resizes the window.

Begin and end frames on the game's thread. The window is `Display.Window`. Any thread can read its `IsVisible` and `IsCloseRequested`.

## Full screen

`Display.IsFullScreen` asks for the window to fill the screen that it's on:

```csharp
Display.IsFullScreen = true;
```

- **The player can change it too,** with Alt+Enter on Windows, or Control+Command+F or the window's green button on macOS. A game's menu has [a row for it](10-ui.md#safe-area-full-screen-frame-rate-volume-and-reduced-motion).
- **The screen keeps its resolution,** and the game draws at that size.
- **A replay** doesn't change its window.
- **A browser** doesn't have it.

## While the window is hidden

When the player minimizes the window, or covers it on macOS, the game slows down to about 10 frames each second. macOS or Windows can slow it down further. A game that has to go on, such as while it's connected to other players, can ask for that:

```csharp
App.IsRunningWhileHidden = true;
```

Then it runs at about 60 frames each second while hidden. The computer can still go to sleep.

## An app that waits

An app, such as [DNA Studio](18-studio.md), doesn't need 60 frames each second. On macOS, it can sleep between frames until the person does something:

```csharp
frame.End();
App.WaitForInput(TimeSpan.MaxValue);
```

- **It returns** when there's input or the window changes, and at least once a second. A gamepad doesn't end the wait. An app that has to look at something sooner gives a shorter time.
- **It doesn't wait** without a window, in a [run that repeats](#runs-that-repeat), on Windows or in a browser.

## Without a window

A test or a tool can run a game without a window, with `HasWindow = false` in its `AppOptions`, or [`--no-window`](#runs-that-repeat):

- The game draws to textures instead, of `Width` by `Height` pixels, or of the [recording's size](02-input.md#recording-and-replaying) in a replay. `TryGetRenderTarget` returns `true`, except in a replay of a frame without an image.
- To look at an image, call `Gpu.WaitIdle` after the frame's `End`, then `ReadPixels` on its render target. Do that before the next frames, because they draw over it.
- Frames don't wait for a display, so the game runs as fast as the computer can. `ElapsedTime` is still the real time, unless the options set a [frame time](#runs-that-repeat).
- There's no thread for the game: its `Run` is called on the thread that calls `App.Run`, which can be any thread.
- Nobody can close the window, so the game has to end by itself, after a [number of frames](#runs-that-repeat), or when it's [stopped with Ctrl+C](#stopping-with-ctrlc). There's no keyboard or mouse either, but [fake input](02-input.md#fake-input) works.
- `Display.Window` isn't alive, and `App.IsRunningWhileHidden` does nothing.
- It still needs a GPU, unless it runs [without one](08-gpu.md#where-it-runs).

## Runs that repeat

A test or a tool can choose how long each frame takes, and how many frames the game runs, in `AppOptions.Automation`:

```csharp
var appOptions = new AppOptions
{
    Id = "my-studio.my-game"u8,
    HasWindow = false,
    Width = 1280,
    Height = 720,
    Automation = new AppAutomationOptions
    {
        FrameTime = TimeSpan.FromSeconds(1.0 / 60),
        FrameCount = 600
    }
};
return App.Run<MyGame>(appOptions);
```

- With `FrameTime`, every frame's `ElapsedTime` is that time, however long the frame really takes. A game that moves with a [`StepClock`](03-time.md) then plays the same each time, given the same [input](02-input.md#fake-input) and random numbers.
- With `FrameCount`, `BeginFrame` returns `false` after that many frames.
- Both are 0 by default: real time, and no limit. Below 0, the game doesn't start.

Every game also reads them from its command line, so a test, CI or a tool can run any game this way without changing it:

```bash
./MyGame --no-window --frame-count 600 --frame-time 0.0166667
```

- `--no-window` runs the game [without a window](#without-a-window).
- `--no-gpu` runs the game [without a GPU](08-gpu.md#where-it-runs).
- `--frame-count` is the number of frames to run, as `FrameCount`.
- `--frame-time` is each frame's time in seconds, as `FrameTime`.
- `--record-input` and `--replay-input` [record or replay the input](02-input.md#recording-and-replaying), in a file.
- `--image-folder` and `--image-interval` [write images of the frames](#images-of-the-frames).
- `--world-file` [writes the values in the game's worlds](02-input.md#finding-what-differs) after the last frame.
- `--worker-thread-count` is the number of [workers](11-workers.md), as `WorkerThreadCount` in `AppOptions.Jobs`. With 0, parallel systems and jobs run on the game's thread, when it waits for them.
- `--hard-budgets` makes the profiler's [budgets hard](15-profiler.md#hard-budgets), as `AreBudgetsHard`.
- `--host` and `--join` [play with others](19-multiplayer.md#hosting-and-joining), in a game that has multiplayer.
- They win over the options, and one with a value can also be written as `--frame-count=600`. A value that isn't a number of 0 or more stops the game before it starts, with an error, and so does anything that isn't one of DNA's options.

## When the game stops because of a problem

When a published game crashes, fails a [check](07-logging.md#checks), can't start, or its `Run` returns something other than 0, a message box says where its [log](07-logging.md#where-the-log-goes) is, and asks whether to start it again in safe mode. It's shown on Windows and macOS, by a game with a window that isn't recorded, replayed or run for a number of frames.

In safe mode, `App.IsSafeMode` is true. The game does the rest:

- **Don't read the player's settings:** start with the defaults, in case one of the player's is the problem.
- **Save settings only when the player changes one,** as usual. That replaces the bad ones.
- **Load and save games as usual.** One that's loaded without the player choosing it, as planetOS's planet is, could be the problem too: start a new one, and leave the saved one as it is.

`--safe-mode` on the command line starts any game in it.

## Images of the frames

A game without a window can write images of its frames, for a person, a test or an AI tool to look at afterwards:

```bash
./MyGame --no-window --frame-count 600 --frame-time 0.0166667 --image-folder images --image-interval 60
```

- `--image-folder` is the folder, which is made if it isn't there, relative to the folder that the game is started in. `--image-interval` writes every Nth frame, here frames 60, 120 and so on up to 600. Without it, every frame gets an image.
- `AppOptions.Automation.ImageFolder` and `ImageInterval` do the same.
- Each image is a PNG named by its frame, counted from 1, such as `images/000060.png`.
- Images are only written by a game without a window that has a GPU. With a window, or [without a GPU](08-gpu.md#where-it-runs), the options do nothing.
- If an image can't be written, the [log](07-logging.md) says why, and the game goes on without images.

## Stopping with Ctrl+C

Ctrl+C in the terminal asks the game to stop. On macOS and Linux, so does `kill` with SIGINT or SIGTERM. `BeginFrame` then returns `false`, so the game ends as usual, and [writes the rest of a recording](02-input.md#recording-and-replaying). The [log](07-logging.md) says why it stopped.

- A second Ctrl+C, or a second signal, ends a game that doesn't stop.
- On Windows, closing the console, logging off and shutting down still end the game at once.
- On Linux, Ctrl+C and signals still end a game built with .NET, not Zero C#, at once.

## Memory budgets

A game declares how much memory it may hold, and how much of it each budget gets:

```csharp
var appOptions = new AppOptions
{
    Id = "my-studio.my-game"u8,
    Memory = new MemoryOptions
    {
        Size = 192 * MemoryOptions.Megabyte,
        GeneralBudget = 32 * MemoryOptions.Megabyte,
        EntitiesBudget = MemoryOptions.Megabyte
    }
};
```

- **`Size` is all of the game's memory,** and each budget takes its bytes from it: `GeneralBudget`, `EntitiesBudget` for [worlds](12-entities.md), `JobsBudget`, `GpuBudget`, and each one that the game adds with `AddBudget`.
- **What the budgets don't take is left.** When they take more than `Size`, the game logs a warning.
- **A game that declares no `Size` has the sum of its budgets.**
- **`GpuBudget` takes from `Size` only where the GPU shares the computer's memory,** as on a Mac.
- **On a computer with less memory than `Size`,** each budget gets less, in proportion.
- **The debug menu shows what each budget uses,** its limit and its peak, in a game that has the [time history](15-profiler.md#time-history). Choose Profile, then Memory budgets, or Memory history for all of the time since the game started.
- **A snapshot is a file with every block that's in memory.** Choose Take memory snapshot in the debug menu's Profile, or press C in either of those views. It's in the folder `snapshots` of the [player's folder](06-files.md#the-players-folder).

## Without `App`

Tools and tests can initialize DNA Framework without a game:

- **All of it,** with `Modules.Initialize` and `Modules.Shutdown`.
- **Only what they need,** such as `Memory` alone. See [Graphics & Compute](08-gpu.md#initializing) for the order.
- **The window's events** are handled with `Display.PumpEvents`, on the main thread.
- **The audio** needs `Audio.Poll` in each frame.
- **`App.Run` fails** if one of them is already initialized.
