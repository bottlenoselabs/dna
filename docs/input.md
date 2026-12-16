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
- Up to 1,024 events can wait. After that, new ones are lost, and the [log](logging.md) says so.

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

On macOS, `CapsLock` is pressed and released at once each time the player presses it. Shortcuts with Command, such as Command+Q to quit, still work, and the game gets their keys too.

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

- The game gets it with `PollEvent` in the next frame, together with the player's own events. Any thread can push events, also while the game runs, and also when the game has [no window](game.md#without-a-window).
- Fake and real events follow the same rules. Pressing a key that's already held does nothing, and neither does releasing or repeating one that isn't.
- To click somewhere, push a `MouseMove` with its `MousePosition` first. The other events get the position that the mouse has at that moment, not the one that's pushed with them.
- An event without a `Type`, or without the `Key` or `MouseButton` that it's for, isn't added. The [log](logging.md) says so.
