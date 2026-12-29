# WebFooter

WebFooter closes a page: one line of text and a few links.

You provide the line as children and `links`.

- Quiet: `text-muted`, 14px, a divider above.
- A copyright or licence line on the left, at most five links on the right.
- **Blazor:** a `footer` element holding `MudText Typo="Typo.body2"` and `MudLink`s.

## Props

```ts
export interface WebFooterProps { /** Copyright or licence line. */ children?: React.ReactNode; links?: Array<{ label: string; href?: string }>; className?: string; }
```

[See it working](../previews/WebFooter.html) (open the file in a browser).
