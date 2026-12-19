Panel is a docked surface with an optional 28px header: the hierarchy, the inspector, the console. With `collapsible` it is a section inside another panel.

You provide a `title`, the content as children, and a container that sizes it (a grid or flex cell). The body scrolls when the content is taller than the panel.

- Sit panels `space-1` apart on a `bg-viewport` ground. They have no border and no shadow.
- Leave `padded` off for trees, lists and logs that run edge to edge; turn it on for forms and prose.
- Put header commands in `actions` as `ghost` Buttons, two or three at most.
- For inspector sections (Transform, Mesh renderer) nest `collapsible` Panels and remove their radius so they stack flush.
- Titles are one or two words. The component uppercases them; write them in sentence case.
