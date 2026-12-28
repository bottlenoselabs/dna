# Coming from MudBlazor

MudBlazor is a Material Design component library for web apps. This table sets each of its components against what the Bottlenose editor has and what Apple's Human Interface Guidelines offer for the same job. "Apple" names the closest HIG component; it does not mean Apple's look is copied.

## Already covered

| MudBlazor | Bottlenose editor | Apple | Notes |
| --- | --- | --- | --- |
| Button, IconButton | `Button` | Buttons | One size. No floating action button; Apple has none either. |
| ToggleIconButton | `Button` with `pressed` | Toggle-style buttons | |
| Checkbox | `Checkbox` | Toggles (checkbox) | |
| Radio | `RadioGroup` | Toggles (radio buttons) | |
| TextField | `TextField` | Text fields | Helper and error text come from `Field`. |
| NumericField | `NumberScrubber` | Steppers, text fields | Drag, type and arrow-key step in one control. |
| Select | `Dropdown` | Pop-up buttons | Single choice only. |
| Slider | `Slider` | Sliders | Horizontal only, as Apple prefers. |
| ColorPicker | `ColorField` | Color wells | Alpha with the `alpha` prop. |
| List | `ListBox` | Lists and tables | |
| TreeView | `TreeRow` | Outline views | You own expansion and selection. |
| Table, SimpleTable | `Table` | Lists and tables | |
| Tabs | `TabBar` | Tab views | |
| Menu | `Menu`, `ContextMenu`, `MenuBar` | Menus, context menus, the menu bar | |
| AppBar, ToolBar | `Toolbar` | Toolbars | |
| Drawer, NavMenu | `Panel` with `TreeRow` | Sidebars | Hidden from the toolbar and View menu. |
| ExpansionPanel | `Panel` with `collapsible` | Disclosure controls | |
| Dialog, MessageBox | `Dialog` | Alerts, sheets | |
| Tooltip | `Tooltip` | Tooltips (Offering help) | |
| ProgressLinear | `ProgressBar` | Progress indicators | |
| Divider | `Separator` | Separators | |
| Field | `Field` | Labels | Ours is the label-plus-control row. |
| Icon | `Icon` | Icons | 63 icons, own set. |
| Text (typography) | type styles | Typography | Six styles. |
| Paper, Container, Grid, Stack | surface and spacing tokens | Layout | Three surfaces, 4px grid. |
| Chart (line, bar) | `Plot` | Charts | One small series only. |
| Chat | `Assistant` | Generative AI | Purpose-built for the agent, not general chat. |
| Timeline | none | none | MudBlazor's is a vertical list of events. Ours is an animation `Timeline`, a different thing. |

## Added to match

These were gaps; each now has a component.

| MudBlazor | Bottlenose editor | Apple | Notes |
| --- | --- | --- | --- |
| ToggleGroup, ButtonGroup | `SegmentedControl` | Segmented controls | One choice among two to five. |
| Popover | `Popover` | Popovers | Non-modal, anchored to its button. |
| Alert | `Notice` | Status shown in context | Inline only; it never floats or times out. |
| ProgressCircular | `Spinner` | Activity indicators | Holds still under reduced motion. |
| Autocomplete | `Autocomplete` | Combo boxes | One value or several. |
| Breadcrumbs | `Breadcrumbs` | Path controls | Middle items fold into a menu. |
| Chip, ChipSet | `Chip`, `Chip.Group` | Token fields | Tag, removable or filter toggle. |
| Badge | `Badge` | Badges | Count or dot; also on `TabBar` tabs. |
| Form, validation | `Form`; `Field` with `hint` and `error`; `invalid` on controls | Text field validation | |
| DataGrid | `Table` with `resizable`, `reorderable`, `filterable`, `groupBy`, `virtual`, editable columns | Lists and tables | Also `hideable` and `multiple`. |
| DropZone, FileUpload | `DropZone` | Drag and drop | Always has a button as well. |
| DatePicker, DateRangePicker, TimePicker | `DateField` | Pickers | ISO dates, ranges, 24-hour time. |

## Left out on purpose

| MudBlazor | Apple | Why not |
| --- | --- | --- |
| Snackbar | none | Apple has no toast. Transient messages are easy to miss while playing; the console and status bar keep them. |
| Switch | Toggles (switch) | In a dense desktop window Apple prefers checkboxes; switches suit settings lists and touch. `Checkbox` already does the job. |
| Button with FAB style | none | A floating action button belongs to Material on mobile. The primary action lives in the toolbar. |
| Card | none | Decorative containers. Panels and Windows are the only surfaces. |
| Avatar, AvatarGroup | none | No people in the editor. Revisit if multi-user editing arrives. |
| Carousel | Page controls | For browsing media on touch devices. |
| Rating | Rating indicators | Nothing to rate. |
| Stepper (wizard) | none | Apple's "stepper" is a plus and minus control, which `NumberScrubber` covers. Multi-step wizards are avoided; use a `Dialog` or a `Window`. |
| Pagination | Page controls | Lists scroll. Pages make sense for web tables, not editor panels. |
| Skeleton | Loading placeholders | Editor panels fill at once from local data. Use `ProgressBar` for real waits. |
| ScrollToTop, SwipeArea | none | Web and touch conveniences. |
| Link | Links in text | Commands are Buttons and menu items. |
| Highlighter | none | Could be folded into search results later; not a component. |
| Overlay, FocusTrap, Hidden, BreakpointProvider, RTLProvider, Element | none | Plumbing, not design. `Dialog` already dims and traps focus. |
