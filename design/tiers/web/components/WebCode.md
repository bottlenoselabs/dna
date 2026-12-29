# WebCode

WebCode shows one command or line of code to copy.

You provide the line as children. `prompt` changes or hides the leading "$".

- One line only, in mono. It scrolls sideways if it is too long; it never wraps.
- Use it for install and clone commands. For longer code use a code block in the documentation.
- **Blazor:** a `MudPaper` with `Elevation="0"` and `Outlined="true"` holding a `code` element.

## Props

```ts
export interface WebCodeProps { /** Shown before the command. Default "$". `false` hides it. */ prompt?: string | false; /** One line. */ children?: React.ReactNode; className?: string; }
```

[See it working](../previews/WebCode.html) (open the file in a browser).
