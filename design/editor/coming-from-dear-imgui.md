# Coming from Dear ImGui

The Bottlenose editor covers the same ground as Dear ImGui's built-in widgets, with its own look. This table maps each ImGui widget to the component that replaces it. It is about function only; none of ImGui's styling is used.

| Dear ImGui | Bottlenose editor | Notes |
| --- | --- | --- |
| `DockSpace`, docking branch | `EditorDockLayout` | Left, right and bottom docks plus floating windows. No nested splits or tabbing one window into another by drag. |
| `BeginDragDropSource` / `Target` | `EditorDragSource`, `EditorDropTarget` | Typed payloads; also built into `EditorTreeRow`, `EditorTable`, `EditorAutocomplete`. |
| `Begin` / `End` window | `EditorWindow` | Floating, movable, collapsible, closable, resizable. |
| Docked window, `BeginChild` | `EditorPanel` | A docked surface; its body scrolls. |
| `CollapsingHeader` | `EditorPanel` with `collapsible` | |
| `TreeNode`, `Selectable` in a tree | `EditorTreeRow` | You own expansion and selection. |
| `BeginTabBar` / `TabItem` | `EditorTabBar` | |
| `BeginMainMenuBar`, `BeginMenuBar` | `EditorMenuBar` | |
| `BeginMenu`, `MenuItem` | `EditorMenu` | Shortcuts, checkmarks, one level of submenu. |
| `BeginPopupContextItem` | `EditorContextMenu` | |
| `BeginPopupModal` | `EditorDialog` | Modal. |
| `OpenPopup` / `BeginPopup` | `EditorPopover` | Non-modal, anchored to its button. |
| `SetTooltip`, `BeginItemTooltip` | `EditorTooltip` | Text and shortcut only. |
| `Button`, `SmallButton` | `EditorButton` | One size. |
| `ArrowButton`, `ImageButton` | `EditorButton` with `icon` | |
| `Checkbox` | `EditorCheckbox` | Adds a mixed state. |
| `RadioButton` | `EditorRadioGroup` | |
| `Combo` | `EditorDropdown` | |
| `ListBox`, `Selectable` | `EditorListBox` | Single or multiple selection. |
| `DragFloat`, `DragInt`, `InputFloat`, `InputInt` | `EditorNumberScrubber` | Drag, type or step in one control. |
| `DragFloat2/3/4`, `InputFloat3` | `EditorVectorField` | Two or three axes. |
| `SliderFloat`, `SliderInt`, `SliderAngle` | `EditorSlider` | Horizontal only. |
| `VSliderFloat` | none | Left out on purpose: sliders are horizontal. |
| `InputText`, `InputTextWithHint` | `EditorTextField` | |
| `InputTextMultiline` | `EditorTextField` with `multiline` | |
| `ColorEdit3/4`, `ColorPicker3/4`, `ColorButton` | `EditorColorField` | `alpha` for opacity, `hdr` for intensity in stops. |
| `ProgressBar` | `EditorProgressBar` | Adds an unknown-length state. |
| `PlotLines`, `PlotHistogram` | `EditorPlot` | |
| `BeginTable` | `EditorTable` | Sorting, selection, striped rows, column resize, filters, in-place editing, column reorder, grouping and virtual rows (the list clipper). No column hiding yet. |
| `Text`, `TextDisabled`, `TextColored` | type styles and colour tokens | `label`, `body`, `value`; `text-muted`; status colours with a word. |
| `LabelText`, the label beside every widget | `EditorField` | Label is on the left, not the right. |
| `Separator`, `SeparatorText` | `EditorSeparator` | |
| `SameLine`, `Spacing`, `Indent`, `Dummy` | spacing tokens | `space-1` to `space-4` on a 4px grid. |
| `Image` | a plain image | |
| `BeginDisabled` | the `disabled` prop on each control | |
| Text filter | `EditorTextField` with the `search` icon | |
| Toolbar (hand-built in ImGui) | `EditorToolbar` | |
| Demo "Console" window | `EditorConsole` | Commands with completion and history, plus chat. |
| Demo "Log" window | `EditorDiagnostics` | Levels, counts, source, expandable detail. |
| none | `EditorTimeline`, `EditorAssetBrowser`, `EditorAssistant`, `EditorAnnotator` | No ImGui equivalent. |

## Not covered yet

- Bullet text, and the style editor and metrics windows from the ImGui demo.
