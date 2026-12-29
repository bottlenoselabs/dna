# Coming from Dear ImGui

Bottlenose Studio covers the same ground as Dear ImGui's built-in widgets, with its own look. This table maps each ImGui widget to the component that replaces it. It is about function only; none of ImGui's styling is used.

| Dear ImGui | Bottlenose Studio | Notes |
| --- | --- | --- |
| `DockSpace`, docking branch | `StudioDockLayout` | Left, right and bottom docks plus floating windows. No nested splits or tabbing one window into another by drag. |
| `BeginDragDropSource` / `Target` | `StudioDragSource`, `StudioDropTarget` | Typed payloads; also built into `StudioTreeRow`, `StudioTable`, `StudioAutocomplete`. |
| `Begin` / `End` window | `StudioWindow` | Floating, movable, collapsible, closable, resizable. |
| Docked window, `BeginChild` | `StudioPanel` | A docked surface; its body scrolls. |
| `CollapsingHeader` | `StudioPanel` with `collapsible` | |
| `TreeNode`, `Selectable` in a tree | `StudioTreeRow` | You own expansion and selection. |
| `BeginTabBar` / `TabItem` | `StudioTabBar` | |
| `BeginMainMenuBar`, `BeginMenuBar` | `StudioMenuBar` | |
| `BeginMenu`, `MenuItem` | `StudioMenu` | Shortcuts, checkmarks, one level of submenu. |
| `BeginPopupContextItem` | `StudioContextMenu` | |
| `BeginPopupModal` | `StudioDialog` | Modal. |
| `OpenPopup` / `BeginPopup` | `StudioPopover` | Non-modal, anchored to its button. |
| `SetTooltip`, `BeginItemTooltip` | `StudioTooltip` | Text and shortcut only. |
| `Button`, `SmallButton` | `StudioButton` | One size. |
| `ArrowButton`, `ImageButton` | `StudioButton` with `icon` | |
| `Checkbox` | `StudioCheckbox` | Adds a mixed state. |
| `RadioButton` | `StudioRadioGroup` | |
| `Combo` | `StudioDropdown` | |
| `ListBox`, `Selectable` | `StudioListBox` | Single or multiple selection. |
| `DragFloat`, `DragInt`, `InputFloat`, `InputInt` | `StudioNumberScrubber` | Drag, type or step in one control. |
| `DragFloat2/3/4`, `InputFloat3` | `StudioVectorField` | Two or three axes. |
| `SliderFloat`, `SliderInt`, `SliderAngle` | `StudioSlider` | Horizontal only. |
| `VSliderFloat` | none | Left out on purpose: sliders are horizontal. |
| `InputText`, `InputTextWithHint` | `StudioTextField` | |
| `InputTextMultiline` | `StudioTextField` with `multiline` | |
| `ColorEdit3/4`, `ColorPicker3/4`, `ColorButton` | `StudioColorField` | `alpha` for opacity, `hdr` for intensity in stops. |
| `ProgressBar` | `StudioProgressBar` | Adds an unknown-length state. |
| `PlotLines`, `PlotHistogram` | `StudioPlot` | |
| `BeginTable` | `StudioTable` | Sorting, selection, striped rows, column resize, filters, in-place editing, column reorder, grouping and virtual rows (the list clipper). No column hiding yet. |
| `Text`, `TextDisabled`, `TextColored` | type styles and colour tokens | `label`, `body`, `value`; `text-muted`; status colours with a word. |
| `LabelText`, the label beside every widget | `StudioField` | Label is on the left, not the right. |
| `Separator`, `SeparatorText` | `StudioSeparator` | |
| `SameLine`, `Spacing`, `Indent`, `Dummy` | spacing tokens | `space-1` to `space-4` on a 4px grid. |
| `Image` | a plain image | |
| `BeginDisabled` | the `disabled` prop on each control | |
| Text filter | `StudioTextField` with the `search` icon | |
| Toolbar (hand-built in ImGui) | `StudioToolbar` | |
| Demo "Console" window | `StudioConsole` | Commands with completion and history, plus chat. |
| Demo "Log" window | `StudioDiagnostics` | Levels, counts, source, expandable detail. |
| none | `StudioTimeline`, `StudioAssetBrowser`, `StudioAssistant`, `StudioAnnotator` | No ImGui equivalent. |

## Not covered yet

- Bullet text, and the style editor and metrics windows from the ImGui demo.
