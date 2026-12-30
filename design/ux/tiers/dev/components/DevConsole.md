# DevConsole

DevConsole is the game's log and command line, drawn inside the running game.

You provide `lines` (each with `text`, and optionally `level` and `time`), the `device`, and `onCommand`.

- It shows the newest few lines. It is a tail, not a history: searching, filtering and copying the log belong in Studio's Diagnostics.
- A warning or error line starts with the word "Warning" or "Error" in its colour. Colour is never the only sign.
- With a keyboard there is a command line at the bottom. Enter runs the command.
- With only a controller there is no typing. Pass `commands`, the pinned and recent commands, and it shows them as a list: up and down move, confirm runs one, back returns input to the game.
- Pin commands from Studio or from a keyboard session, so they are there when only a controller is.
- An unknown command gets an error line, never silence.
- Put it in a `DevWindow`, in a bottom corner.
- This is a Dev-tier component. It has no chat, channels or mentions; those are in `StudioConsole`.

## Props

```ts
export type DevDevice = 'keyboard' | 'gamepad';
export type DevAction = 'move' | 'change' | 'confirm' | 'back' | 'open' | 'next';

export interface DevConsoleLine {
  text: string;
  level?: 'info' | 'warning' | 'error';
  time?: string;
}

export interface DevConsoleProps {
  lines: DevConsoleLine[];
  /** How many of the newest lines to show. Default 8. */
  max?: number;
  /** With `keyboard` there is a command line. With `gamepad` there is a list of `commands` to pick from instead. */
  device?: DevDevice;
  /** Pinned and recent commands, offered when there is no keyboard. */
  commands?: string[];
  onCommand?: (text: string) => void;
  onBack?: () => void;
  autoFocus?: boolean;
  className?: string;
}
```

[See it working](../previews/DevConsole.html) (open the file in a browser).
