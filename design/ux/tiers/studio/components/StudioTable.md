# StudioTable

StudioTable shows rows of data in columns that can be sorted: profiler samples, asset lists, log entries.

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
- `rowDrag` (a function from row to `{ type, data, label }`) makes rows draggable onto a `StudioDropTarget`.
- `groupBy` (a column id) gathers rows under collapsible group headers with a count.
- `reorderable` lets people drag a header to move its column. With a header focused, Alt+Left and Alt+Right do the same.
- `virtual` draws only the rows in view, for lists in the thousands. It needs `rowsVisible` or a fixed height on its container.
- Up and Down move between rows; Enter selects.

## Props

```ts
export interface StudioTableProps {
  columns: TableColumn[];
  /** Each row needs a unique `id` and one value per column id. */
  rows: Array<{ id: string | number; [key: string]: any }>;
  /** Controlled sort; you sort the rows. Give `defaultSort` to let the table sort them. */
  sort?: TableSort | null;
  defaultSort?: TableSort;
  onSort?: (sort: TableSort) => void;
  /** One row id, or an array with `multiple`. */
  selected?: string | number | Array<string | number>;
  defaultSelected?: string | number | Array<string | number>;
  onSelect?: (selected: any, row: any) => void;
  /** Allow several selected rows, with Ctrl-click and Shift-click. */
  multiple?: boolean;
  /** Show a column chooser in the header. */
  hideable?: boolean;
  /** Make rows draggable. */
  rowDrag?: (row: any) => DragPayload;
  /** Column id to group rows by, under collapsible headers. */
  groupBy?: string;
  /** Let people drag headers to reorder columns. */
  reorderable?: boolean;
  onReorder?: (columnIds: string[]) => void;
  /** Draw only the rows in view. Needs `rowsVisible` or a fixed height. */
  virtual?: boolean;
  /** Let people drag column edges. */
  resizable?: boolean;
  /** Show a row of filter fields under the header. */
  filterable?: boolean;
  /** Called when an editable cell is committed. */
  onEdit?: (rowId: string | number, columnId: string, value: string | number) => void;
  /** Shown when filters leave no rows. */
  emptyText?: string;
  /** Alternate row shades. Default true. */
  striped?: boolean;
  /** Body rows shown before the table scrolls. */
  rowsVisible?: number;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}
```

[See it working](../previews/StudioTable.html) (open the file in a browser).
