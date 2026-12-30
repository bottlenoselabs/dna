# Coming from MudBlazor

MudBlazor is a Material Design component library for web apps. This table sets each of its components against what Bottlenose Studio has and what Apple's Human Interface Guidelines offer for the same job. "Apple" names the closest HIG component; it does not mean Apple's look is copied.

## Already covered

| MudBlazor | Bottlenose Studio | Apple | Notes |
| --- | --- | --- | --- |
| Button, IconButton | `StudioButton` | Buttons | One size. No floating action button; Apple has none either. |
| ToggleIconButton | `StudioButton` with `pressed` | Toggle-style buttons | |
| Checkbox | `StudioCheckbox` | Toggles (checkbox) | |
| Radio | `StudioRadioGroup` | Toggles (radio buttons) | |
| TextField | `StudioTextField` | Text fields | Helper and error text come from `StudioField`. |
| NumericField | `StudioNumberScrubber` | Steppers, text fields | Drag, type and arrow-key step in one control. |
| Select | `StudioDropdown` | Pop-up buttons | Single choice only. |
| Slider | `StudioSlider` | Sliders | Horizontal only, as Apple prefers. |
| ColorPicker | `StudioColorField` | Color wells | Alpha with the `alpha` prop. |
| List | `StudioListBox` | Lists and tables | |
| TreeView | `StudioTreeRow` | Outline views | You own expansion and selection. |
| Table, SimpleTable | `StudioTable` | Lists and tables | |
| Tabs | `StudioTabBar` | Tab views | |
| Menu | `StudioMenu`, `StudioContextMenu`, `StudioMenuBar` | Menus, context menus, the menu bar | |
| AppBar, ToolBar | `StudioToolbar` | Toolbars | |
| Drawer, NavMenu | `StudioPanel` with `StudioTreeRow` | Sidebars | Hidden from the toolbar and View menu. |
| ExpansionPanel | `StudioPanel` with `collapsible` | Disclosure controls | |
| Dialog, MessageBox | `StudioDialog` | Alerts, sheets | |
| Tooltip | `StudioTooltip` | Tooltips (Offering help) | |
| ProgressLinear | `StudioProgressBar` | Progress indicators | |
| Divider | `StudioSeparator` | Separators | |
| Field | `StudioField` | Labels | Ours is the label-plus-control row. |
| Icon | `StudioIcon` | Icons | 63 icons, own set. |
| Text (typography) | type styles | Typography | Six styles. |
| Paper, Container, Grid, Stack | surface and spacing tokens | Layout | Three surfaces, 4px grid. |
| Chart (line, bar) | `StudioPlot` | Charts | One small series only. |
| Chat | `StudioAssistant` | Generative AI | Purpose-built for the agent, not general chat. |
| Timeline | none | none | MudBlazor's is a vertical list of events. Ours is an animation `StudioTimeline`, a different thing. |

## Added to match

These were gaps; each now has a component.

| MudBlazor | Bottlenose Studio | Apple | Notes |
| --- | --- | --- | --- |
| ToggleGroup, ButtonGroup | `StudioSegmentedControl` | Segmented controls | One choice among two to five. |
| Popover | `StudioPopover` | Popovers | Non-modal, anchored to its button. |
| Alert | `StudioNotice` | Status shown in context | Inline only; it never floats or times out. |
| ProgressCircular | `StudioSpinner` | Activity indicators | Holds still under reduced motion. |
| Autocomplete | `StudioAutocomplete` | Combo boxes | One value or several. |
| Breadcrumbs | `StudioBreadcrumbs` | Path controls | Middle items fold into a menu. |
| Chip, ChipSet | `StudioChip`, `StudioChip.Group` | Token fields | Tag, removable or filter toggle. |
| Badge | `StudioBadge` | Badges | Count or dot; also on `StudioTabBar` tabs. |
| Form, validation | `StudioForm`; `StudioField` with `hint` and `error`; `invalid` on controls | Text field validation | |
| DataGrid | `StudioTable` with `resizable`, `reorderable`, `filterable`, `groupBy`, `virtual`, editable columns | Lists and tables | Also `hideable` and `multiple`. |
| DropZone, FileUpload | `StudioDropZone` | Drag and drop | Always has a button as well. |
| DatePicker, DateRangePicker, TimePicker | `StudioDateField` | Pickers | ISO dates, ranges, 24-hour time. |

## Left out on purpose

| MudBlazor | Apple | Why not |
| --- | --- | --- |
| Snackbar | none | Apple has no toast. Transient messages are easy to miss while playing; the console and status bar keep them. |
| Switch | Toggles (switch) | In a dense desktop window Apple prefers checkboxes; switches suit settings lists and touch. `StudioCheckbox` already does the job. |
| Button with FAB style | none | A floating action button belongs to Material on mobile. The primary action lives in the toolbar. |
| Card | none | Decorative containers. Panels and Windows are the only surfaces. |
| Avatar, AvatarGroup | none | No people in Studio. Revisit if multi-user editing arrives. |
| Carousel | Page controls | For browsing media on touch devices. |
| Rating | Rating indicators | Nothing to rate. |
| Stepper (wizard) | none | Apple's "stepper" is a plus and minus control, which `StudioNumberScrubber` covers. Multi-step wizards are avoided; use a `StudioDialog` or a `StudioWindow`. |
| Pagination | Page controls | Lists scroll. Pages make sense for web tables, not Studio panels. |
| Skeleton | Loading placeholders | Studio panels fill at once from local data. Use `StudioProgressBar` for real waits. |
| ScrollToTop, SwipeArea | none | Web and touch conveniences. |
| Link | Links in text | Commands are Buttons and menu items. |
| Highlighter | none | Could be folded into search results later; not a component. |
| Overlay, FocusTrap, Hidden, BreakpointProvider, RTLProvider, Element | none | Plumbing, not design. `StudioDialog` already dims and traps focus. |
