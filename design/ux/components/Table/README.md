Table shows rows of data in columns that can be sorted: profiler samples, asset lists, log entries.

You provide `columns` (`id`, `label`, and optionally `width`, `align`, `mono`, `sortable`, `render`) and `rows` (objects with an `id` and a value per column).

- Rows alternate `bg-panel` and `bg-raised` so the eye can follow a row across a wide table. Turn it off with `striped={false}` for two-column tables.
- The selected row stays highlighted with `toggle-on`.
- Numbers are right-aligned and `mono`. Text is left-aligned.
- A sortable header shows a chevron for the current direction. The table sorts its own rows unless you pass `sort` and `onSort` and sort them yourself.
- Header labels are one or two words; put the unit in the header ("Time ms"), not in every cell.
- `resizable` adds a drag handle on each column edge. With the handle focused, Left and Right resize.
- `filterable` adds a row of filter fields under the header. A column opts out with `filterable: false`. "No rows match" shows when everything is filtered out.
- A column with `editable` can be changed in place: double-click the cell, or press F2 on the row. Enter or leaving the cell commits and calls `onEdit(rowId, columnId, value)`; Escape cancels.
- `multiple` lets several rows be selected: click selects one, Ctrl-click (Command on a Mac) adds or removes one, Shift-click selects a run. `selected` is then an array.
- `hideable` adds a column chooser at the right end of the header. At least one column always stays.
- `rowDrag` (a function from row to `{ type, data, label }`) makes rows draggable onto a `DropTarget`.
- `groupBy` (a column id) gathers rows under collapsible group headers with a count.
- `reorderable` lets people drag a header to move its column. With a header focused, Alt+Left and Alt+Right do the same.
- `virtual` draws only the rows in view, for lists in the thousands. It needs `rowsVisible` or a fixed height on its container.
- Up and Down move between rows; Enter selects.
