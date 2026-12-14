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
            case InputEventType.MouseMove:
                Turn(inputEvent.MouseMovement);
                break;
        }
    }

    if (Input.IsDown(Key.W))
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
- `PollEvent` gives each event once. Events that the game doesn't poll are gone at the next `BeginFrame`.
- Mouse moves with nothing in between are added up into one event, and so are turns of the wheel.
- There can be 1,024 events in a frame. If there are more, the rest are lost, and the [log](logging.md) says so.

When the player switches to another program, everything that's held is released, with its events.

## What's held now

`Input.IsDown` tells whether a key or mouse button is held, and `Input.MousePosition` where the mouse is, both at the start of the frame. They stay the same for the whole frame, and don't need `PollEvent`.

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
