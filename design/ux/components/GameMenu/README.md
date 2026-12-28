GameMenu is the list a player moves through with a controller, keyboard or mouse: actions, doors to other screens, and settings changed in place.

You provide `items` and handle `onSelect`, `onChange` and `onBack`. Optional: `tabs` with `tab` and `onTab` for categories, `device` for the control glyphs, and `narrow` for menus with no values.

- An item is `{ id, label, kind, value, hint }`. Kinds: `action` runs something, `submenu` opens another screen, `toggle`, `option` and `slider` hold a setting.
- **Focus is blue, chosen is grey.** The focused row has a 4px `accent` bar and a `bg-raised` fill. A setting's current value, and the current tab, use `toggle-on`. A row can show both.
- Rows are 64px tall at 1080p. Show at most 8 before the list scrolls.
- Up and down move and wrap around. Disabled rows are skipped. Left and right change the focused setting at once; there is no separate "apply" unless the change could break the display.
- Confirm on a toggle or option steps it forward, so a player who never finds left and right can still change it.
- Give every setting a `hint`: one sentence, shown under the list while the row has focus, saying what it does.
- The footer shows the controls for the focused row and updates as focus moves. Pass `device` from whichever input the player used last.
- Labels are sentence case, with no shortcuts and no ellipses. Order rows by how often they are used, with the safe default first and anything destructive last, marked `danger`.
- Remember focus. Coming back to a screen puts the player on the row they left from.
- A destructive row never acts at once. It opens a `GameDialog`.
- Tabs are for settings categories only, at most five, switched with the shoulder buttons.
