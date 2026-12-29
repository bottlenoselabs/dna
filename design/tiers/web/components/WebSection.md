# WebSection

WebSection groups part of a page under a title.

You provide a `title` and the content. Optional: an `action` at the right of the title.

- The title is `web-title` (24px). Sections are separated by 48px.
- The `action` is one `text` `WebButton` or a link: "See all".
- A page is a `WebHero` followed by sections. Do not nest sections.
- **Blazor:** `MudText Typo="Typo.h2"` followed by the content, with `Class="mb-12"` on the wrapper.

## Props

```ts
export interface WebSectionProps { /** `web-title`. */ title?: React.ReactNode; /** A link or button at the right of the title. */ action?: React.ReactNode; children?: React.ReactNode; className?: string; }
```

[See it working](../previews/WebSection.html) (open the file in a browser).
