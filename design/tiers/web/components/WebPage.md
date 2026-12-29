# WebPage

WebPage is the frame for a page's content: a centred column with a maximum width.

You put the page's `WebHero`, `WebSection`s and `WebFooter` inside it. The `WebAppBar` goes outside, so it spans the window.

- At most 1152px wide with 24px of padding at the sides.
- It sets the web type: 16px text on a 24px line, in IBM Plex Sans.
- Running text inside should stay under 72 characters wide.
- **Blazor:** `MudContainer MaxWidth="MaxWidth.Large"`.

## Props

```ts
export interface WebPageProps { children?: React.ReactNode; className?: string; style?: React.CSSProperties; }
```

[See it working](../previews/WebPage.html) (open the file in a browser).
