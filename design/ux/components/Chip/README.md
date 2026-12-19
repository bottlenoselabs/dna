Chip is a small token for a tag, a filter or an item in a set.

You provide the text as children. Add `onRemove` to make it removable, or `onClick` with `selected` to make it a filter toggle. Wrap several in `Chip.Group` with a `label`.

- A plain chip is a read-only tag. A chip with a remove button is one value in an editable set: tags, layers, ignored paths.
- A filter chip toggles: on is `toggle-on`, like a pressed Button. Put filter chips in one row above the list they filter.
- `count` adds a number after the label, as a small badge. Give it a `status` (`error`, `warning`, `success`) and the badge takes that colour, so a filter for errors shows its count in the error colour whether the chip is on or off.
- One or two words. An icon only where every chip in the group has one.
- Chips are not buttons for commands, and not status: use `Badge` for counts and `Notice` for messages.
