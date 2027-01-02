# Input

The keyboard, the mouse and gamepads come in as events. Each frame has its own, in `InputEvents`, without the ones that the [debug menu](15-profiler.md#time-history) used:

```csharp
while (App.BeginFrame(out var frame))
{
    foreach (ref readonly var inputEvent in frame.InputEvents)
    {
        switch (inputEvent.Type)
        {
            case InputEventType.KeyDown when inputEvent.Key == Key.W:
                Jump();
                break;
            case InputEventType.KeyDown when inputEvent.Key == Key.D:
                isWalking = true;
                break;
            case InputEventType.KeyUp when inputEvent.Key == Key.D:
                isWalking = false;
                break;
            case InputEventType.MouseMove:
                AimAt(inputEvent.MousePosition);
                break;
        }
    }

    if (isWalking)
    {
        position += walkVelocity;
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
| `Text` | The player types or pastes a character, while a [text field](10-ui.md#text-fields) has focus | `Character`, its Unicode code point |
| `TextCommand` | The player selects all, copies or cuts, while a text field has focus | `TextCommand`: `SelectAll`, `Copy` or `Cut` |
| `GamepadButtonDown`, `GamepadButtonUp` | The player presses or releases a gamepad's button | `Gamepad`, `GamepadButton` |
| `GamepadStickMove` | A gamepad's stick moves | `Gamepad`, `GamepadStick`, `StickPosition` |
| `GamepadAdded` | A gamepad connects, or was already connected when the game started | `Gamepad` |
| `GamepadRemoved` | A gamepad is unplugged or turned off | `Gamepad` |

- `App.BeginFrame` gives the frame the events that came in since the last one, up to the moment that the game can start on it.
- Any part of the game can read them, until the frame's `End`. The next frame doesn't have them again, so keep what a later step needs, such as the last buttons of a combo, in a [component](12-entities.md).
- A frame gets up to 1,024 events. After that, new ones are lost, and the [log](07-logging.md) says so.

A `KeyUp`, `MouseButtonUp` or `GamepadButtonUp` is never lost. When the player switches to another program, everything that's held is released, with its events. So a game can rely on these events to know what's held, as `isWalking` does above.

## Keys

A `Key` is a place on the keyboard, named after what's there on a US keyboard.

- **`W`, `A`, `S` and `D` are in the same place on every keyboard,** also on a French one, where they say Z, Q, S and D.
- **Don't use keys to read text that the player types,** because the letters would be wrong on other keyboards. A [text field](10-ui.md#text-fields) reads it.
- **`Input.GetKeyName(key)`** is what a key says on the player's keyboard, such as A for `Key.Q` on a French one. In a browser, it's what a US keyboard says. Only show it: it isn't the same on every computer, so a game's state can't depend on it.
- **`Input.KeyboardKind`** is `Mac` on a Mac, also in a browser, and `Windows` elsewhere. Use it to draw a keyboard.

| `Key` | On a Mac | On a PC |
| --- | --- | --- |
| `LeftSuper`, `RightSuper` | Command | Windows |
| `LeftAlt`, `RightAlt` | Option | Alt |
| `Backspace` | Delete | Backspace |
| `Delete` | Forward delete | Delete |
| `IsoBackslash` | Next to the left Shift, on keyboards that have a key there | The same |

On macOS, `CapsLock` is pressed and released at once each time the player presses it. Shortcuts with Command, such as Command+Q to quit, still work, and on Windows, Alt+F4 still closes the window. The game gets their keys too, but not in a browser.

In a browser, there's no `Text` or `TextCommand` yet.

`Display.Copy(text)` puts a text of up to 8,192 bytes on the clipboard, on macOS and Windows.

## Mouse

| Property | What it is |
| --- | --- |
| `MousePosition` | Where the mouse is, in pixels from the top left of the image. It goes up to the `Width` and `Height` of the frame's render target, and beyond them when the mouse is outside of the window |
| `MouseMovement` | How far it moved, in pixels, right and down |
| `MouseWheel` | How far the wheel turned, in notches: `Y` is up, and `X` is right. Trackpads give parts of a notch |

`Display.IsMouseKeptInWindow` keeps the mouse from leaving the window, such as during a fight:

```csharp
Display.IsMouseKeptInWindow = !menus.IsShown;
```

- **Let it go in menus,** so that the player can reach the window's title bar and other programs.
- **Another program gets the mouse** when the player switches to it. It's kept again once the player is back, and points inside the window.
- **In a replay or a browser,** it does nothing.
- **`Display.MouseArea`** keeps it in a part of the window, in pixels.

`Display.IsMouseHidden` hides the mouse and holds it where it is, such as while it turns a camera. Its `MouseMovement` goes on, also past the edges of the window and the screen:

```csharp
Display.IsMouseHidden = camera.IsDragging;
```

When you turn it off, the mouse is back where it was. The same rules apply as when it's kept in the window.

## Gamepads

Up to four gamepads can be used, on a Mac, on Windows and in a browser. Windows has only the ones that work with XInput, such as an Xbox controller. A browser has only the ones whose buttons it knows, once the player presses one.

```csharp
case InputEventType.GamepadButtonDown when inputEvent.GamepadButton == GamepadButton.West:
    Jump();
    break;
case InputEventType.GamepadStickMove when inputEvent.GamepadStick == GamepadStick.Left:
    walkDirection = inputEvent.StickPosition;
    break;
```

- **`Gamepad`** is its number, from 1 to 4. A gamepad that's removed gives its number to the next one.
- **A `GamepadButton` is a place on the gamepad.** `South`, `East`, `West` and `North` are the four on the right, because their letters differ between gamepads. `LeftStick` and `RightStick` are the sticks when they're pressed.
- **`StickPosition`** is right and up, from the middle. Its length is 1 at the edge, and 0 near the middle.
- **A stick that's held still sends nothing,** so keep its last position, as `walkDirection` does.
- **A gamepad that's removed** releases its buttons and its sticks go back to the middle first, as when the player switches to another program.

## Actions

`InputActions` knows which keys and buttons do each of a game's actions, which are an enum:

```csharp
var actions = default(InputActions<PlayerAction>);
actions.Add(PlayerAction.Jump, Key.W);
actions.Add(PlayerAction.Jump, GamepadButton.West);

while (App.BeginFrame(out var frame))
{
    foreach (ref readonly var inputEvent in frame.InputEvents)
    {
        _ = actions.HandleEvent(inputEvent, Ui.HandleEvent(inputEvent));
    }

    clock.Advance(frame.ElapsedTime);
    while (clock.TryStep())
    {
        if (actions.IsDown(PlayerAction.Jump))
        {
            Jump();
        }

        actions.EndStep();
    }

    frame.End();
}
```

- **An action is down while one of its controls is held,** and until the next `EndStep` after a press, so a quick press isn't lost between two steps.
- **`HandleEvent`** returns `true` if the event is for an action. Its second argument says that something else used the event, such as a menu: a press then does nothing, but a release still counts.
- **`ReleaseAll`** releases everything that's held, such as when a menu opens.
- **There can be 16 actions,** numbered from 0 to 15. Each has up to two keys or mouse buttons, and two gamepad buttons.
- **A player can choose their own** in a [game menu](10-ui.md#controls).

## Fake input

A test or a tool can play a game without a person. `Input.PushEvent` adds an event, as if the player did it:

```csharp
var press = new InputEvent
{
    Type = InputEventType.KeyDown,
    Key = Key.W
};
Input.PushEvent(press);
```

- The game gets it in the next frame, together with the player's own events. Any thread can push events, also when the game has [no window](01-game.md#without-a-window).
- Fake and real events follow the same rules. Pressing a key that's already held does nothing, and neither does releasing or repeating one that isn't.
- To click somewhere, push a `MouseMove` with its `MousePosition` first. The other events get the position that the mouse has at that moment, not the one that's pushed with them.
- An event without a `Type`, or without the `Key`, button or stick that it's for, isn't added. The [log](07-logging.md) says so.

## Recording and replaying

A game can write down its input and play it again, to find a bug that a player ran into, or to test that it still plays the same:

```bash
./MyGame --record-input input.txt
./MyGame --replay-input input.txt
```

`AppOptions.Automation.RecordInput` and `ReplayInput` do the same, and the command line wins over them. The file's path is relative to the folder that the game is started in.

A recording whose name ends in `.txt` is text, so people and AI tools can read and write it too. Any other is binary, which is smaller. A game replays both, and this makes one from the other:

```bash
dotnet src/cs/production/tools/Recordings/Recordings.cs input.recording input.txt
```

Each line of the text is for a frame, by its number, counted from 1:

```text
1 Time 0.0166667
1 Size 1280 720
2 Time 0.0166667
2 MouseMove 412.5 300 3 -1
2 KeyDown W
2 MouseButtonDown Left
3 Time 0.0172413
3 KeyUp W
3 MouseWheel 0 1.5
3 State 5f1d3a0c9b2e7d48
```

- `Time` is the frame's `ElapsedTime`, in seconds. A frame without one gets its usual time.
- `Size` is the size of the frame's image, in pixels, when it differs from the last frame's. `0 0` is a frame without an image, such as while the window is hidden.
- `State` is the hash of the game's state at the end of the frame. See [Checking that a replay plays the same](#checking-that-a-replay-plays-the-same).
- An event is its `InputEventType`, then its `Key` or `MouseButton`, by name. `MouseMove` has the position, then the movement, and `MouseWheel` has the wheel's turn. A gamepad's event has its number first, as in `GamepadStickMove 1 Left 0.5 -0.25`.
- **Everything the player types or pastes is in it,** as the numbers of its characters. Don't share a recording in which someone typed something private, such as a password.
- Lines go in the order of their frames. Blank lines and lines that start with `#` are skipped.

A recording that you write can move the mouse to a widget of the [Ui](10-ui.md) by its names, so it still works after the widget moves:

```text
10 MouseMoveTo "#menu bar" > "Window"
10 MouseButtonDown Left
11 MouseButtonUp Left
14 MouseMoveTo "#menu bar" > "Window" > "Memory"
14 MouseButtonDown Left
15 MouseButtonUp Left
```

- **The names are what the widget is in, then its label,** each in quotes, with ` > ` between them. The first is a window's title, or `#menu bar`, `#toolbar`, `#left dock`, `#right dock` or `#bottom dock`. A menu, a dropdown and each `Ui.PushId` around the widget are names too, and a number from `Ui.PushId` is in brackets instead, such as `"Items" > [2] > "Remove"`.
- **The `Ui` has to show the widget in the frame before.** A menu that opens shows its items a few frames after the click.
- **The replay stops with an error,** as when the state differs, if the widget isn't there, can't be clicked, is out of sight or is behind a window.
- **A frame can have one `MouseMoveTo`.** It becomes a `MouseMove` to the middle of the widget.

While it replays:

- **The game gets the recording's events** in their frames, and nothing else: the player's input and pushed events are ignored.
- **Each frame has the recording's size,** or the game's `Width` by `Height` if the recording has none. A window shows it scaled to fit. In a browser, the game keeps the page's size, and the log warns if it differs, because the game can then play differently.
- **After the recording's last frame,** `BeginFrame` returns `false`, and the game ends as usual.
- **`App.IsRecordingOrReplaying` is `true`,** as it is while recording, so a game can leave out what differs between computers, such as saved settings. `App.IsReplaying` is `true` only in a replay, which doesn't save maps or clips.
- **A replay that can't be read** stops the game before it starts, and the [log](07-logging.md) says why.

A replay plays the same as the recording only if the game does the same with the same input and times. Random numbers, for one, have to come from the same seed. A game can also record while it replays, to compare the two files.

### Recording a match

A game that hosts or joins a [match](19-multiplayer.md) records what the other players sent too. Its replay needs no `--host` or `--join`, and connects to nobody:

```bash
./MyGame --host --record-input host.txt
./MyGame --replay-input host.txt
```

- **Record the host and the client to find why a client was removed,** then replay each one.
- **`Host` or `Join` says which one it was,** `Match` is what the match started with, and `Packet` is what arrived from another player in that frame.
- **The other players' input is in it,** but not their IP addresses, which are replaced with made-up ones, also in the log.

### Checking that a replay plays the same

A game adds its state to each frame's state hash, so that a replay checks it:

```csharp
frame.AddToStateHash(clock.StepCount);
frame.AddToStateHash(world);
frame.End();
```

- A [world](12-entities.md) adds all of its entities, components, tags, singletons and systems' fields, private ones too.
- What isn't the game's state is marked with `[NotState]`, on a struct or a field: what's only drawn, what's read from a file or never changes, and what a system calculates again each time. A field with a pointer or a `Handle<T>` has to be marked ([`DnaEntities0003`](../03-working-on-dna/03-compiler-rules.md#entity-rules)).
- What's outside of the world is added as a value, or a span of values, of any unmanaged type. Add whole numbers, floats and vectors, not a `Handle<T>`, or structs with gaps between their fields, whose bytes can differ when their values don't.
- While the game replays, its hash is compared with the recording's at the end of each frame. If they differ, or if the game added nothing, the [log](07-logging.md) says which frame, and `App.Run` returns 1, so that a test or a CI job fails.
- A recording without `State` lines, such as a written one, isn't checked.
- When the game isn't recording or replaying, `AddToStateHash` does nothing, so it costs almost nothing to leave in.

A recording replays in the game built with .NET or with Zero C#, and on another computer, when the game's math gives the same bits there. Use [`Maths`](04-maths.md), and DNA's vectors, quaternions and matrices, not `MathF`, `Math` or `System.Numerics`.

### Finding what differs

`--world-file`, or `AppOptions.Automation.WorldFile`, writes the state of each [world](12-entities.md) to a text file after the last frame. That's the frame that differs, if the replay stops there. To compare it, replay the version that played the same to that frame:

```bash
./MyGame --replay-input input.txt --world-file new.txt
./MyOldGame --replay-input input.txt --frame-count 812 --world-file old.txt
diff old.txt new.txt
```

Each line starts with what it's about, such as an entity's number and its component:

```text
#12 Grazer 5f1d3a0c9b2e7d48
#12 Grazer.Hunger 0.4173261
```

- **A component's first line has the hash of its state.** If only that line differs, what differs is a private field, or a value that the file doesn't show in full, such as an array.
- **What's marked `[NotState]` is left out,** and so are properties that are calculated.
- **It works without a replay too,** with `--frame-count`.
- **If the file can't be written,** `App.Run` returns 1.
