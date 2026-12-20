# Input

The keyboard and the mouse come in as events. Poll them in a loop at the start of each frame:

```csharp
while (Game.BeginFrame(out var frame))
{
    while (Input.PollEvent(out var inputEvent))
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown when inputEvent.Key == Key.Space:
                Jump();
                break;
            case InputEventType.KeyDown when inputEvent.Key == Key.W:
                isWalking = true;
                break;
            case InputEventType.KeyUp when inputEvent.Key == Key.W:
                isWalking = false;
                break;
            case InputEventType.MouseMove:
                Turn(inputEvent.MouseMovement);
                break;
        }
    }

    if (isWalking)
    {
        position += forward * speed;
    }

    frame.End();
}
```

## Events

Events come in the order they happened. Each one has the `MousePosition` at that moment, and what its type needs:

| Type | When | It has |
| --- | --- | --- |
| `KeyDown`, `KeyUp` | The player presses or releases a key | `Key` |
| `KeyRepeat` | A key is held, such as to move through a menu. The player's settings decide how often | `Key` |
| `MouseButtonDown`, `MouseButtonUp` | The player presses or releases a mouse button | `MouseButton` |
| `MouseMove` | The mouse moves | `MouseMovement` |
| `MouseWheel` | The wheel turns, or the player scrolls on a trackpad | `MouseWheel` |

- `Game.BeginFrame` gives the frame the events that came in since the last one. Those that come in during the frame are for the next frame.
- `PollEvent` gives each event once. Events that the game doesn't poll wait for the next frame.
- Mouse moves with nothing in between are added up into one event, and so are turns of the wheel.
- Up to 1,024 events can wait. After that, new ones are lost, and the [log](07-logging.md) says so.

A `KeyUp` or `MouseButtonUp` is never lost: each key and button that's held has room for one. If a `KeyDown` is lost, its `KeyUp` doesn't come either. When the player switches to another program, everything that's held is released, with its events. So a game can rely on these events to know what's held, as `isWalking` does above.

## Keys

A `Key` is a place on the keyboard, named after what's there on a US keyboard. So `W`, `A`, `S` and `D` are in the same place on every keyboard, also on a French one, where they say Z, Q, S and D. Don't use keys to read text that the player types, because the letters would be wrong on other keyboards. DNA has nothing for text yet.

| `Key` | On a Mac | On a PC |
| --- | --- | --- |
| `LeftSuper`, `RightSuper` | Command | Windows |
| `LeftAlt`, `RightAlt` | Option | Alt |
| `Backspace` | Delete | Backspace |
| `Delete` | Forward delete | Delete |
| `IsoBackslash` | Next to the left Shift, on keyboards that have a key there | The same |

On macOS, `CapsLock` is pressed and released at once each time the player presses it. Shortcuts with Command, such as Command+Q to quit, still work, and the game gets their keys too. On Windows, Alt+F4 still closes the window, and the game gets its keys too, but pressing Alt doesn't open the window's menu.

## Mouse

| Property | What it is |
| --- | --- |
| `MousePosition` | Where the mouse is, in pixels from the top left of the picture. It goes up to the `Width` and `Height` of the frame's render target, and beyond them when the mouse is outside of the window |
| `MouseMovement` | How far it moved, in pixels, right and down |
| `MouseWheel` | How far the wheel turned, in notches: `Y` is up, and `X` is right. Trackpads give parts of a notch |

Clicks on the window's title bar, and the click that brings the window to the front, don't reach the game.

The mouse can't be hidden or kept in the window yet, which a first-person game needs.

## Fake input

A test or a tool can play a game without a person. `Input.PushEvent` adds an event, as if the player did it:

```csharp
var press = new InputEvent
{
    Type = InputEventType.KeyDown,
    Key = Key.Space
};
Input.PushEvent(press);
```

- The game gets it with `PollEvent` in the next frame, together with the player's own events. Any thread can push events, also while the game runs, and also when the game has [no window](01-game.md#without-a-window).
- Fake and real events follow the same rules. Pressing a key that's already held does nothing, and neither does releasing or repeating one that isn't.
- To click somewhere, push a `MouseMove` with its `MousePosition` first. The other events get the position that the mouse has at that moment, not the one that's pushed with them.
- An event without a `Type`, or without the `Key` or `MouseButton` that it's for, isn't added. The [log](07-logging.md) says so.

## Recording and replaying

A game can write down its input, and play it again later, such as to find a bug that a player ran into, or to test that a game still plays the same:

```bash
./MyGame --record-input input.txt
./MyGame --replay-input input.txt
```

`GameOptions.Automation.RecordInput` and `ReplayInput` do the same, and the command line wins over them. The file's path is relative to the folder that the game is started in.

A recording is text, so people and AI tools can read and write it too. Each line is for a frame, by its number, counted from 1:

```text
1 Time 0.0166667
2 Time 0.0166667
2 MouseMove 412.5 300 3 -1
2 KeyDown W
2 MouseButtonDown Left
3 Time 0.0172413
3 KeyUp W
3 MouseWheel 0 1.5
3 State 5f1d3a0c9b2e7d48
```

- `Time` is the frame's `ElapsedTime`, in seconds.
- `State` is the hash of the game's state at the end of the frame, in 16 hexadecimal digits. See [Checking that a replay plays the same](#checking-that-a-replay-plays-the-same).
- An event is its `InputEventType`, then its `Key` or `MouseButton`, by name. `MouseMove` has the position, then the movement, and `MouseWheel` has the wheel's turn.
- The other events have the mouse's position at the end, but only if it changed without a `MouseMove`. Otherwise the mouse is where the last `MouseMove` put it, or at 0, 0.
- Lines go in the order of their frames. Blank lines and lines that start with `#` are skipped.

While it replays, the game gets the recording's events in their frames, and nothing else: the player's input and pushed events are ignored. Each frame with a `Time` gets that `ElapsedTime`. A frame without one gets its usual time, so a written replay can leave them out. After the recording's last frame, `BeginFrame` returns `false`, as if the player closed the window, and the game ends as usual. A replay that can't be read stops the game before it starts, and the [log](07-logging.md) says which line is wrong.

A replay plays the same as the recording only if the game does the same with the same input and times. Random numbers, for one, have to come from the same seed. A game can also record while it replays, to compare the two files.

### Checking that a replay plays the same

A game can say what its state is, so that a replay checks it. In each frame, it adds the values that matter to the frame's state hash:

```csharp
frame.AddToStateHash(clock.StepCount);
frame.AddToStateHash(world.Get<Climate>().Ice);
frame.AddToStateHash(camera.LookingAt);
frame.End();
```

`AddToStateHash` takes a value or a span of values of any unmanaged type, and hashes their bytes. Add whole numbers, floats and vectors, not structs with gaps between their fields, whose bytes can differ when their values don't. While the game records, each frame's hash is written as a `State` line. While it replays, the game's hash is compared with the recording's at the end of each frame. If they differ, or if the game added nothing, the [log](07-logging.md) says which frame, `BeginFrame` returns `false`, and `Game.Run` returns 1 so that a test or a CI job fails. A recording without `State` lines, such as a written one, isn't checked.

When the game isn't recording or replaying, `AddToStateHash` does nothing, so it costs almost nothing to leave in.

A recording replays in the game built with .NET or with Zero C#, and on another computer, when the game's math gives the same bits there. `MathF.Sin` and the other functions of `MathF` and `Math` like it come from the operating system's C library, so they can differ between Windows, macOS, Linux and Zero C#. `System.Numerics` differs between .NET and Zero C#, which has its own. Use [`Maths`](04-maths.md), and DNA's vectors, quaternions and matrices, which give the same bits everywhere. `float.Lerp` uses `MultiplyAddEstimate`, which rounds once, as a fused multiply-add, on a CPU that has one, and twice on a CPU that doesn't, so the results differ by a bit. .NET's JIT fuses on x64 CPUs with AVX2 and on every arm64 CPU, so DNA publishes for x64 with `x86-64-v3`, which has AVX2 and FMA, and Zero C#'s `float.Lerp` rounds once too.
