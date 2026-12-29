# WebStatus

WebStatus says what state something is in: a coloured dot and a word.

You provide the `status` and the word as children.

- The word is required. Colour alone never carries a status.
- `success`, `warning` and `error` mean the same here as in every other tier. Do not use them for decoration.
- Use it in table cells and lists. For a message about something that just happened use `WebAlert`.
- **Blazor:** a `MudIcon` dot or `MudBadge Dot="true"` with `Color.Success`, `Color.Warning` or `Color.Error`, next to `MudText`.

## Props

```ts
export interface WebStatusProps { status?: 'success' | 'warning' | 'error' | 'neutral'; /** The status in words. Required: colour alone is not enough. */ children: React.ReactNode; }
```

[See it working](../previews/WebStatus.html) (open the file in a browser).
