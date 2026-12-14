# Game

`Game` starts what a game needs in the right order, and runs its frames:

```csharp
if (Game.Start(new GameOptions { Title = "My game"u8, Width = 1280, Height = 720 }).IsError)
{
    return 1;
}

while (Game.BeginFrame(out var frame))
{
    if (frame.TryGetRenderTarget(out var renderTarget))
    {
        var commands = frame.Commands;
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = renderTarget, ClearColor = clearColor });
        commands.EndRenderPass();
    }

    frame.End();
}

Game.Stop();
return 0;
```

- `Start` initializes the memory, the platform, a window and the GPU. If one of them fails, it shuts down the ones before it and returns the error. Set the memory's budgets with `GameOptions.Memory`.
- `BeginFrame` handles the window's events, waits until the GPU is at most one frame behind, frees the last frame's [frame memory](#frame-memory), and gives the next frame. It returns `false` when the player closes the window or quits.
- `TryGetRenderTarget` gives the texture to draw to. It returns `false` while the player can't see the window, such as when it's minimized or covered. See [While the window is hidden](#while-the-window-is-hidden). `Commands` can still be used, for work that doesn't draw to the window.
- `End` sends the frame to the GPU and shows it. Each `BeginFrame` that returns `true` needs an `End`, also before a `continue`. Without one, the frame isn't shown.
- `Stop` waits for the GPU, destroys the GPU objects that are left, and shuts everything down in the opposite order.

Call them all on the thread that the program starts on, because macOS only allows windows there. While the player resizes the window, macOS keeps that thread to itself, and the game waits. The window is `Game.Window`.

## While the window is hidden

When the player minimizes or covers the window, the game slows down to about 10 frames each second, so it uses little of the computer, and macOS can slow it down further. A game that has to go on, such as while it's connected to other players, can ask for that, and stop asking when it no longer needs it:

```csharp
Game.IsRunningWhileHidden = true;
```

Then it runs at about 50 frames each second while hidden, and macOS doesn't slow it down. The computer can still go to sleep.

## Frame memory

`Memory.Frame` is memory for one frame. There's nothing to free:

```csharp
var visible = Memory.Frame.Allocate<int>(enemies.Count);
```

It's only there until the next `BeginFrame`. `AllocateForNextFrame` keeps it for one frame longer.

## Without `Game`

Tools and tests can initialize only what they need, such as `Memory` alone. See [Graphics & Compute](gpu.md#initializing) for the order. `Game.Start` returns an error if one of them is already initialized.
