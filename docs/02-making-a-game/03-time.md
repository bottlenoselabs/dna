# Time

`frame.ElapsedTime` is how long it's been since the last frame. It's zero in the first one, unless the game's options set a [frame time](01-game.md#runs-that-repeat). Use it for what only has to look right, such as a camera that moves smoothly.

## Steps

Move the game itself in steps that are always the same length, with a `StepClock`. The game then plays the same on every computer, whether it draws 30 or 120 frames each second:

```csharp
var clock = new StepClock(stepsPerSecond: 60);

while (App.BeginFrame(out var frame))
{
    clock.Advance(frame.ElapsedTime);
    while (clock.TryStep())
    {
        lastPosition = position;
        position += velocity * clock.StepSeconds;
    }

    var drawnPosition = Vector2.Lerp(lastPosition, position, clock.StepFraction);
    Draw(drawnPosition);
    frame.End();
}
```

- `Advance` adds the frame's time to the clock.
- `TryStep` returns `true` for each step that's due. That can be none in a fast frame, and a few in a slow one.
- `StepFraction` is how far the clock is from the last step to the next, from 0 to 1. Draw between the last two steps with it, as above, so movement looks smooth.
- `StepCount` and `Time` are how many steps there were, and how long that is in the game.

A frame can have no steps, so don't handle [input events](02-input.md) inside of a step. Handle them once for each frame, and keep what the player wants until the next step uses it.

## Pausing and slow motion

```csharp
clock.IsPaused = true;
clock.Speed = 0.5;
```

- **A paused clock** has no steps.
- **`Speed`** makes the clock slower or faster than real time.
- **`StepOnce`** adds one step, also while the clock is paused, such as to look at a bug one step at a time.
- **`DropLateSteps`** keeps at most one of the steps that are due, such as after waiting for another computer.
- **`GoTo`** sets the step that the clock is at, such as after a game is loaded.
- **Frames go on as usual,** so menus and the camera can still move with `frame.ElapsedTime`.

## Long frames

If a frame takes longer than `MaximumElapsedTime`, a quarter of a second by default, the clock leaves out the rest. So the game doesn't jump ahead after a breakpoint in the debugger.

The clock is then behind real time. A multiplayer game has to expect that, as a client of a [match](19-multiplayer.md) does.

## More than one clock

A game can have as many clocks as it needs. For example, a simulation that needs fewer steps can run in the same loop:

```csharp
var weatherClock = new StepClock(stepsPerSecond: 20);
```

A test can give a clock any time it wants instead of the frame's.
