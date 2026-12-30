# StudioConsole

StudioConsole is Studio's command line and chat: typed commands with their results, and messages between people in the same session. Engine errors, warnings and logs live in `StudioDiagnostics`, not here.

You provide `entries`, handle `onSubmit(text, mode)`, and optionally pass `commands` for completion and `onClear`. Put it in a docked `StudioPanel` area or a `StudioWindow`; it fills its container.

- An entry is `{ id, time, level, text }`. `level` is `command` for what someone typed, `result` for its plain output, `error` when a command fails, `info` for session notices ("Mara joined the session."), and `chat` with an `author`.
- Two chips at the top show or hide commands and chat. The text filter narrows by content.
- The input sends as a command or as chat, chosen with the segmented control on its left. The mode is always visible, so a chat line is never run as a command by mistake. Pass `chat={false}` for a command-only console.
- In command mode, typing shows matching commands with their usage; Tab completes, Up and Down recall earlier input.
- **Channels.** Pass `channels` (`id`, `label`) and chat gains a "send to" picker beside the input and a channel filter in the header. Each chat line shows its channel as a small tag. `onSubmit` receives the channel as its third argument.
- **Mentions.** Pass `users` (`name`, optional `role`) and typing `@` in chat suggests people; Tab or Enter completes. Mentions are bold in the log. Pass `me` and lines that mention you get a raised background and a dot, so they stand out without a new colour.
- Unknown commands answer with an `error` line that says what to do next.
- The log follows new output while you are at the bottom, and stays put once you scroll up to read.
- Text is mono. Chat text is sans, so it reads as people, not engine.

## Props

```ts
export interface StudioConsoleProps {
  entries: ConsoleEntry[];
  onSubmit?: (text: string, mode: 'command' | 'chat', channel?: string) => void;
  /** Chat channels. Adds a send-to picker and a channel filter. */
  channels?: Array<{ id: string; label: string }>;
  channel?: string;
  defaultChannel?: string;
  onChannel?: (id: string) => void;
  /** People who can be mentioned with @. */
  users?: Array<{ name: string; role?: string }>;
  /** Your own name, so lines that mention you stand out. */
  me?: string;
  /** Known commands, for completion. */
  commands?: ConsoleCommand[];
  mode?: 'command' | 'chat';
  defaultMode?: 'command' | 'chat';
  onModeChange?: (mode: 'command' | 'chat') => void;
  /** Set false for a command-only console. */
  chat?: boolean;
  /** Give this to show the clear button. */
  onClear?: () => void;
  placeholder?: string;
  chatPlaceholder?: string;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioConsole.html) (open the file in a browser).
