# Coming from Dear ImGui

Dear ImGui is often used for overlays drawn in the game itself: a metrics window, a frame graph, a debug menu. Those belong to the Dev tier.

| Dear ImGui | Dev tier | Notes |
|---|---|---|
| `ShowMetricsWindow`, `Text` readouts | `DevStat` | One number with its name and unit. |
| `PlotLines`, `PlotHistogram` in an overlay | `DevGraph` | One series with a budget line. |
| A debug `Begin` / `End` window | `DevWindow` | Fixed in a corner; focus moves between windows with one button. |
| `BeginMainMenuBar` debug menus, `Checkbox`, `Combo`, `SliderFloat` in a debug window | `DevMenu` | One list of toggles, options, sliders and actions, usable with a controller alone. |
| Log window with `InputText` | `DevConsole` | A command line with a keyboard; a list of pinned commands without one. |
| `NavEnableGamepad` | Built in | Every Dev component works with a d-pad, confirm and back. |
