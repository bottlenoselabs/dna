# StudioTooltip

StudioTooltip shows a short name for a control, and its shortcut, after the pointer rests on it or it takes keyboard focus. Given `content` it becomes a rich tooltip: a short explanation that locks in place after a countdown, so you can move into it and open the tooltips of the terms inside.

You provide `text`, optionally `shortcut`, and wrap exactly one control. For a rich tooltip also provide `content`, and mark terms inside it with `StudioTooltip.Term`.

**Label tooltips**

- Every icon-only Button gets one. The text is the command's name as it appears in the menu bar: "Move", "Step Forward".
- A brief phrase only: what the control does, never how to use it or why. No full stops.
- Change the text with the control's state: "Hide sidebar" when shown, "Show sidebar" when hidden.
- It appears after half a second on hover and at once on focus. It never locks and never holds anything interactive.
- The control still needs its own `aria-label`; the tooltip does not replace it.

**Rich tooltips and locking**

- Use one when a term or a value needs a sentence or two of explanation: what a setting does, where a number comes from.
- When it opens, a thin bar along its bottom edge fills over `lockAfter` (1.2 seconds by default). Until the bar is full the tooltip follows the usual rule: move away and it closes at once.
- When the bar is full the tooltip is locked. Its border brightens, it shows "Locked", and it stays open while the pointer is over it or its control. You can now move into it.
- A locked tooltip closes 0.3 seconds after the pointer leaves it, at once on a click elsewhere, and on Escape.
- Inside a locked tooltip, a `StudioTooltip.Term` is a word with a dotted underline. Rest on it and its own tooltip opens, with its own countdown. Lock that one and you can go a level deeper.
- Escape closes only the innermost tooltip and returns focus to its term.
- With the keyboard: focus the control and the tooltip opens at once and locks after the same countdown. Tab then moves through its terms.
- Keep it to three levels. If an explanation needs more, link to the documentation.
- A rich tooltip explains. It never holds buttons, fields or anything that changes state: that is a Popover.
- The countdown bar is one of the few things in Studio that moves. With reduced motion it is shown full and still, and the tooltip locks after the same time.

## Props

```ts
export interface StudioTooltipProps {
  /** The command's name, or the title of a rich tooltip. A brief phrase, no full stop. */
  text?: string;
  /** Makes it a rich tooltip: a short explanation that may hold `Tooltip.Term`s. A rich tooltip locks. */
  content?: React.ReactNode;
  /** How long a rich tooltip must stay open before it locks, in ms. Default 1200. 0 never locks. */
  lockAfter?: number;
  /** Width of a rich tooltip in px. Default 280. */
  width?: number;
  /** Show already locked. For previews and screenshots only. */
  defaultLocked?: boolean;
  /** Shown after the text in mono: "W". */
  shortcut?: string;
  /** Hover delay in ms. Default 500. */
  delay?: number;
  /** Show on mount. For previews and screenshots only. */
  defaultOpen?: boolean;
  /** Exactly one control. */
  children?: React.ReactNode;
}

export interface TooltipTermProps {
  /** Title of the nested tooltip. */
  title?: string;
  /** Body of the nested tooltip. May hold further terms. */
  content: React.ReactNode;
  lockAfter?: number;
  delay?: number;
  width?: number;
  defaultOpen?: boolean;
  defaultLocked?: boolean;
  /** The word or phrase in the sentence. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioTooltip.html) (open the file in a browser).
