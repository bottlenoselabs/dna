TextField is a text input: search, object names, asset paths.

You provide a `label` for assistive tech, a `value` with `onChange` (or a `defaultValue`), and a width from its container or `style`.

- Use `icon` with the `search` icon for search and filter fields, and a short placeholder: "Search".
- The placeholder is a hint, never the only label. Put the property name beside the field in `text-muted`, or pass `label`.
- `mono` for paths, identifiers and expressions.
- `multiline` with `rows` makes it a text area for notes and descriptions.
- For numbers use `NumberScrubber`, which can be dragged and stepped.
