# Game

`Game` starts what a game needs in the right order, and runs its frames:

```csharp
if (Game.Start(new GameOptions { Title = "My game"u8, Width = 1280, Height = 720 }).IsError)
{
    return 1;
}

while (Game.BeginFrame(out var frame))
{
    var commands = frame.Commands;
    commands.BeginRenderPass(new GpuRenderPass { ColorTarget = frame.RenderTarget, ClearColor = clearColor });
    commands.EndRenderPass();
    Game.EndFrame();
}

Game.Stop();
return 0;
```

- `Start` initializes the memory, the platform, a window and the GPU. If one of them fails, it shuts down the ones before it and returns the error. Set the memory's budgets with `GameOptions.Memory`.
- `BeginFrame` handles the window's events, waits until the GPU is at most one frame behind, frees the last frame's [frame memory](#frame-memory), and gives the frame to draw. It returns `false` when the player closes the window or quits. While the window can't show a frame, it waits.
- `EndFrame` sends the frame to the GPU and shows it. Each `BeginFrame` that returns `true` needs an `EndFrame`, also before a `continue`. Without one, the frame isn't shown.
- `Stop` waits for the GPU, destroys the GPU objects that are left, and shuts everything down in the opposite order.

Call them all on the thread that the program starts on, because macOS only allows windows there. The window is `Game.Window`.

## Frame memory

`Memory.Frame` is memory for one frame. There's nothing to free:

```csharp
var visible = Memory.Frame.Allocate<int>(enemies.Count);
```

It's only there until the next `BeginFrame`. `AllocateForNextFrame` keeps it for one frame longer.

## Without `Game`

Tools and tests can initialize only what they need, such as `Memory` alone. See [Graphics & Compute](gpu.md#initializing) for the order. `Game.Start` returns an error if one of them is already initialized.
