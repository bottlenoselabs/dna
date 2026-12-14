# Input

`Input` has the keyboard and the mouse, for the frame that the game is in:

```csharp
while (Game.BeginFrame(out var frame))
{
    if (Input.IsDown(Key.W))
    {
        position += forward * speed;
    }

    if (Input.WasPressed(Key.Space) || Input.WasPressed(MouseButton.Left))
    {
        Jump();
    }

    frame.End();
}
```

- `IsDown` is `true` for as long as the key or button is held.
- `WasPressed` and `WasReleased` are `true` for one frame. If a player presses and releases a key between two frames, both are `true` and `IsDown` is `false`, so a quick press isn't lost. A key that's held doesn't repeat.

`Game.BeginFrame` updates the input, and it stays the same until the next one, so all of the game's code sees the same input in a frame. The main thread collects it from the operating system meanwhile, also while a frame takes long.

When the player switches to another program, everything that's held is released.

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
| `MouseMovement` | How far it moved since the last frame, in pixels, right and down |
| `MouseWheel` | How far the wheel turned since the last frame, in notches: `Y` is up, and `X` is right. Trackpads give parts of a notch |

Clicks on the window's title bar, and the click that brings the window to the front, don't reach the game.

The mouse can't be hidden or kept in the window yet, which a first-person game needs.
