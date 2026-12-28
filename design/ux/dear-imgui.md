# Coming from Dear ImGui

The Bottlenose editor covers the same ground as Dear ImGui's built-in widgets, with its own look. This table maps each ImGui widget to the component that replaces it. It is about function only; none of ImGui's styling is used.

| Dear ImGui | Bottlenose editor | Notes |
| --- | --- | --- |
| `DockSpace`, docking branch | `DockLayout` | Left, right and bottom docks plus floating windows. No nested splits or tabbing one window into another by drag. |
| `BeginDragDropSource` / `Target` | `DragSource`, `DropTarget` | Typed payloads; also built into `TreeRow`, `Table`, `Autocomplete`. |
| `Begin` / `End` window | `Window` | Floating, movable, collapsible, closable, resizable. |
| Docked window, `BeginChild` | `Panel` | A docked surface; its body scrolls. |
| `CollapsingHeader` | `Panel` with `collapsible` | |
| `TreeNode`, `Selectable` in a tree | `TreeRow` | You own expansion and selection. |
| `BeginTabBar` / `TabItem` | `TabBar` | |
| `BeginMainMenuBar`, `BeginMenuBar` | `MenuBar` | |
| `BeginMenu`, `MenuItem` | `Menu` | Shortcuts, checkmarks, one level of submenu. |
| `BeginPopupContextItem` | `ContextMenu` | |
| `BeginPopupModal` | `Dialog` | Modal. |
| `OpenPopup` / `BeginPopup` | `Popover` | Non-modal, anchored to its button. |
| `SetTooltip`, `BeginItemTooltip` | `Tooltip` | Text and shortcut only. |
| `Button`, `SmallButton` | `Button` | One size. |
| `ArrowButton`, `ImageButton` | `Button` with `icon` | |
| `Checkbox` | `Checkbox` | Adds a mixed state. |
| `RadioButton` | `RadioGroup` | |
| `Combo` | `Dropdown` | |
| `ListBox`, `Selectable` | `ListBox` | Single or multiple selection. |
| `DragFloat`, `DragInt`, `InputFloat`, `InputInt` | `NumberScrubber` | Drag, type or step in one control. |
| `DragFloat2/3/4`, `InputFloat3` | `VectorField` | Two or three axes. |
| `SliderFloat`, `SliderInt`, `SliderAngle` | `Slider` | Horizontal only. |
| `VSliderFloat` | none | Left out on purpose: sliders are horizontal. |
| `InputText`, `InputTextWithHint` | `TextField` | |
| `InputTextMultiline` | `TextField` with `multiline` | |
| `ColorEdit3/4`, `ColorPicker3/4`, `ColorButton` | `ColorField` | `alpha` for opacity, `hdr` for intensity in stops. |
| `ProgressBar` | `ProgressBar` | Adds an unknown-length state. |
| `PlotLines`, `PlotHistogram` | `Plot` | |
| `BeginTable` | `Table` | Sorting, selection, striped rows, column resize, filters, in-place editing, column reorder, grouping and virtual rows (the list clipper). No column hiding yet. |
| `Text`, `TextDisabled`, `TextColored` | type styles and colour tokens | `label`, `body`, `value`; `text-muted`; status colours with a word. |
| `LabelText`, the label beside every widget | `Field` | Label is on the left, not the right. |
| `Separator`, `SeparatorText` | `Separator` | |
| `SameLine`, `Spacing`, `Indent`, `Dummy` | spacing tokens | `space-1` to `space-4` on a 4px grid. |
| `Image` | a plain image | |
| `BeginDisabled` | the `disabled` prop on each control | |
| Text filter | `TextField` with the `search` icon | |
| Toolbar (hand-built in ImGui) | `Toolbar` | |
| Demo "Console" window | `Console` | Commands with completion and history, plus chat. |
| Demo "Log" window | `Diagnostics` | Levels, counts, source, expandable detail. |
| none | `Timeline`, `AssetBrowser`, `Assistant`, `Annotator` | No ImGui equivalent. |

## Not covered yet

- Bullet text, and the style editor and metrics windows from the ImGui demo.
