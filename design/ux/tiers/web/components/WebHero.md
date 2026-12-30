# WebHero

WebHero opens a page: a title, a sentence or two, and what to do first.

You provide the `title`, and usually a `lead` and `actions`. Optional: `kicker`, `art`, and children such as a `WebCode` line.

- It holds the page's one `web-display` title (40px). No other heading on the page is that size.
- The lead is at most 60 characters wide and two sentences long.
- Actions are one `primary` `WebButton` and at most one other.
- `art` sits on the right and drops below on narrow screens. The logo may be used here, as drawn; nothing else on the page uses a gradient.
- 48px of space above and below.
- **Blazor:** a `MudGrid` with the text in one `MudItem` and the art in another; the title is `MudText Typo="Typo.h1"`.

## Props

```ts
export interface WebHeroProps {
  /** Small uppercase line above the title. */
  kicker?: React.ReactNode;
  /** The page's one `web-display` title. */
  title: React.ReactNode;
  /** One or two sentences. */
  lead?: React.ReactNode;
  /** One primary `WebButton` and at most one other. */
  actions?: React.ReactNode;
  /** A picture on the right. The logo may go here. */
  art?: React.ReactNode;
  children?: React.ReactNode;
  className?: string;
}
```

[See it working](../previews/WebHero.html) (open the file in a browser).
