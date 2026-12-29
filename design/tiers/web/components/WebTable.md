# WebTable

WebTable shows rows of the same kind of thing so they can be compared.

You provide `columns` and `rows`, and a `label`.

- A column is `{ id, label, align, mono, render }`. Numbers, versions and codes are `mono` and usually right-aligned.
- The first column is the row's name, in full `text`. Other columns are `text-muted` unless they render something.
- Status cells use `WebStatus`.
- No stripes and no shadows. Rows are separated by a `divider` line.
- `dense` tightens the rows for tools and dashboards. Text is never smaller than 14px on the web.
- It scrolls sideways inside its own frame on narrow screens.
- **Blazor:** `MudTable` or `MudSimpleTable` with `Elevation="0"`, `Outlined="true"`, and `Dense="true"` for the dense form.

## Props

```ts
export interface WebTableProps { columns: WebTableColumn[]; rows: any[]; /** Name for assistive technology. */ label?: string; /** Tighter rows for tools and dashboards. */ dense?: boolean; emptyText?: string; className?: string; }
```

[See it working](../previews/WebTable.html) (open the file in a browser).
