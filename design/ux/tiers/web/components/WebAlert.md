# WebAlert

WebAlert reports something in the page, next to what it is about: a result, a warning, a problem.

You provide the `status` and the message. Optional: a `title` and one `action`.

- Put it where the person is already looking: above the form that failed, under the button that was pressed. Do not use a pop-up for anything a person must not miss.
- An error says what happened and what to do next, and names nothing as the person's fault.
- The left edge and the icon carry the status colour; the text stays readable in `text` and `text-muted`.
- One action at most, a `text` `WebButton`.
- **Blazor:** `MudAlert` with `Variant.Outlined` and `Severity`. Prefer it to `MudSnackbar`.

## Props

```ts
export interface WebAlertProps { status?: 'info' | 'success' | 'warning' | 'error'; title?: React.ReactNode; children?: React.ReactNode; /** One `WebButton`, variant `text`. */ action?: React.ReactNode; className?: string; }
```

[See it working](../previews/WebAlert.html) (open the file in a browser).
