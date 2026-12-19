Console is the editor's command line and chat: typed commands with their results, and messages between people in the same session. Engine errors, warnings and logs live in `Diagnostics`, not here.

You provide `entries`, handle `onSubmit(text, mode)`, and optionally pass `commands` for completion and `onClear`. Put it in a docked `Panel` area or a `Window`; it fills its container.

- An entry is `{ id, time, level, text }`. `level` is `command` for what someone typed, `result` for its plain output, `error` when a command fails, `info` for session notices ("Mara joined the session."), and `chat` with an `author`.
- Two chips at the top show or hide commands and chat. The text filter narrows by content.
- The input sends as a command or as chat, chosen with the segmented control on its left. The mode is always visible, so a chat line is never run as a command by mistake. Pass `chat={false}` for a command-only console.
- In command mode, typing shows matching commands with their usage; Tab completes, Up and Down recall earlier input.
- **Channels.** Pass `channels` (`id`, `label`) and chat gains a "send to" picker beside the input and a channel filter in the header. Each chat line shows its channel as a small tag. `onSubmit` receives the channel as its third argument.
- **Mentions.** Pass `users` (`name`, optional `role`) and typing `@` in chat suggests people; Tab or Enter completes. Mentions are bold in the log. Pass `me` and lines that mention you get a raised background and a dot, so they stand out without a new colour.
- Unknown commands answer with an `error` line that says what to do next.
- The log follows new output while you are at the bottom, and stays put once you scroll up to read.
- Text is mono. Chat text is sans, so it reads as people, not engine.
