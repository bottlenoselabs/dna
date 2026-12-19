Notice is a message shown in place, inside the panel it is about: a warning that something is stale, an error that needs fixing, a confirmation that something finished.

You provide the message as children, a `status` (`info`, `success`, `warning`, `error`), and optionally a `title`, an `action` Button and `onDismiss`.

- Put it next to the thing it describes, and leave it there until the situation changes. It does not time out or float.
- It never blocks. If a decision is needed before anything else can happen, use a `Dialog`.
- Say what is wrong and what to do: "Lightmaps are out of date for 3 scenes." with a "Bake lighting" action.
- The icon carries the status colour; the text stays `text`. The surface is the same for every status.
- One action at most. `onDismiss` only for information that people may not care about.
- An `error` notice is announced at once by assistive tech; the others are announced politely.
