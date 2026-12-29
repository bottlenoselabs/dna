# StudioAnnotator

StudioAnnotator lets people mark up a captured frame before sending it to the assistant: drag a box around an area, or click to drop a numbered pin.

You provide the frame as children (an image or any element), the `marks` array and `onChange`. Put it inside a `StudioFrame` with `state="captured"`, so the picture is labelled as a capture and says when it was taken.

- Marks are numbered in the order they were made so a note can say "1 slides, 2 clips".
- Each number is a button that removes its mark. Offer "Clear marks" beside the frame.
- Marks are `accent` with a dark outline so they show on any frame.
- Positions are percentages of the frame, so marks survive resizing and can be sent with the screenshot as data.
- Drawing needs a pointer. The typed or spoken note is the equal alternative, so never require a mark.
- `readOnly` shows marks on a sent screenshot.

## Props

```ts
export interface StudioAnnotatorProps {
  marks: AnnotatorMark[];
  onChange?: (marks: AnnotatorMark[]) => void;
  /** Show marks without letting them be added or removed. */
  readOnly?: boolean;
  className?: string;
  style?: React.CSSProperties;
  /** The captured frame. */
  children?: React.ReactNode;
}
```

[See it working](../previews/StudioAnnotator.html) (open the file in a browser).
