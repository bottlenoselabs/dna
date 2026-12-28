# Editor tier

The in-game editor is for developers and exists in development builds only. It is drawn by the engine over the running scene. Its components are all named `Editor…`.

## Editor principles

The rest of this page is about the editor tier.

- **The content is the hero.** Chrome stays neutral grey. Colour in the UI always means something: `accent` is what you can act on next (focus, the one primary action, the highlighted menu item), `toggle-on` is what is already selected or on, `axis-x`, `axis-y`, `axis-z` are the three world axes and nothing else, and `success`, `warning`, `error` are status and nothing else.
- **Dense, on a 4px grid.** Every gap and inset is a spacing token. Rows and controls are 24px tall with `label` text; panel headers and tabs are 28px; panels sit `space-1` apart on `bg-viewport`.
- **Depth by lightness, not shadow.** Three surfaces step up: `bg-viewport`, then `bg-panel`, then `bg-raised`. Docked panels have no shadows. Only surfaces that float (menus, dropdown lists, dialogs) take `shadow-float`, with a `border-strong` edge and `radius-lg`.
- **Numbers are data.** Anything a person reads as a value or scrubs with the mouse uses the `value` style in mono so digits line up.
- **No motion in the chrome.** Hover, selection, expand and collapse change instantly. Only the game moves. The exceptions are a `EditorProgressBar` with no known length, a `EditorSpinner`, and the countdown bar on a rich `EditorTooltip` before it locks, which move to show work or time is passing and hold still when the system asks for reduced motion.
- **Opaque over the game.** Every editor surface is a solid colour. Nothing is translucent or blurred, so text stays legible over any frame.
- **Development builds only.** The whole editor is a development tool. None of it ships to players, so nothing in it needs a "dev" label.

## Choosing a control

- One on/off option: `EditorCheckbox`. An on/off state in a toolbar: a `pressed` Button. One tool or mode out of a few: `EditorSegmentedControl`.
- One of two to five options that are all worth seeing: `EditorRadioGroup`. One of up to a dozen: `EditorDropdown`. One of very many, found by typing: `EditorAutocomplete`. One or several of many named things: `EditorListBox`.
- A number with no natural limits, or where the exact digit matters: `EditorNumberScrubber`. A number inside a fixed range, set by feel: `EditorSlider`, always horizontal with the minimum on the left.
- Three numbers that are one vector: `EditorVectorField`. A colour: `EditorColorField`.
- Every property is a `EditorField`: label left, control right, 24px tall. Fields go in a `EditorForm`, which gives them one label column and one control column so everything lines up.
- A field's rules go in its `EditorField` `hint`; a broken rule shows as its `error`, under the control.
- A few related settings behind a button: `EditorPopover`. More than about six controls, or something to keep open: `EditorWindow`.
- Every icon-only Button has a `EditorTooltip` with the command's name and shortcut.
- Long work shows a `EditorProgressBar` with a real percentage whenever one is known, and a label that names the step. A `EditorSpinner` is for small things with no known length.
- Status that people should see but need not answer is a `EditorNotice` in the panel it concerns, or a `EditorBadge` on the tab that holds it. There are no toasts: nothing appears and vanishes on a timer.
- A `EditorDialog` interrupts only for a decision that cannot be undone. Its buttons name the action; never "Yes", "No" or "OK". Cancel is on the left and the action on the right. A destructive action is a `danger` Button, never `primary`, and such a dialog has no default button. Information that needs no decision goes in the console or status bar.
- Lists and tables keep the selected row highlighted. Multi-column tables alternate row shades.

## Console and Diagnostics

- The `EditorConsole` is where people type: commands with their results, and chat with others in the session. `EditorDiagnostics` is where the engine reports: errors, warnings and information. They are separate panels, so a flood of warnings never buries a conversation or a command's answer.
- In the Console, commands and chat share one input with the mode always shown beside it. Nothing typed as chat is ever run. Commands complete with Tab and recall with Up; an unknown command gets an error line, not silence.
- Console chat has channels and @mentions. A line that mentions you is raised and marked with a dot.
- In Diagnostics, every line has a time, a level shown as icon and word, and where it came from. A line opens to its detail, with Copy, Open source and Ask assistant.
- The tab that holds Diagnostics carries a `EditorBadge` with the error count.

## Assets

- Assets have two forms: the raw file people edit, and the cooked form the game loads. `EditorAssetBrowser` shows both and whether they match.
- State is always words with an icon: "Cooked", "Raw changed", "Not cooked", "Cooking 42%", "Waiting to reload", or why it failed.
- A failed cook never removes the working asset from the game.

## Hot reload

Hot reload means: save a raw file in any tool, and the running game shows the change without a restart. The editor's job is to stay out of the way and still leave no doubt about what happened.

**What happens to an asset**

| Step | Assets panel says | Status bar says |
|---|---|---|
| The raw file changes on disk | Raw changed | |
| It is cooked | Cooking 42% | Reloading 1 |
| It is swapped into the running game | Reloaded just now, then Cooked | Reloaded T_Wood · 0.4 s, for 5 seconds |
| The cook or the swap fails | The reason, in `error` | 1 failed to reload, until fixed |
| It cannot swap in yet | Waiting to reload | 1 waiting |

**Rules**

- **Never interrupt.** A reload never opens a dialog, a panel or a popover, never moves focus, and never changes the selection, the scroll position or whether the game is playing.
- **One place reports it.** The `EditorHotReload` control in the status bar. There are no toasts.
- **Success is quiet and brief.** One line for 5 seconds. Successful reloads are not written to Diagnostics.
- **Failure is loud and lasting.** The status bar count stays in `error` until the asset reloads cleanly, and Diagnostics gets one entry with the file and line. The game keeps running the last good version, and the entry says which one.
- **Fixing it clears it.** Saving a corrected file retries by itself. Nobody has to dismiss anything.
- **Batches are one event.** When many files change at once, such as after switching branch, report "Reloading 42" and then "Reloaded 42 assets · 3.1 s", with a `EditorProgressBar` while it runs.
- **Say when it cannot swap.** An asset that can only load on the next run says "Reloads on next run". One that must wait for Stop says "Waiting to reload". Neither is an error.
- **Off means off.** With hot reload off, nothing is swapped in. Changed assets are counted as waiting, and "Reload now" applies them on demand.
- **Menu and shortcut.** Assets ▸ Hot Reload is a checked item. Assets ▸ Reload Changed Assets is `Ctrl+R`.
- **Words.** "Reloaded", "Failed to reload", "Waiting". Not "hot-swapped", "live-linked" or "synced".

## Docking

- `EditorDockLayout` holds the editor together: tabbed docks on the left, right and bottom of the game view, and floating windows over it.
- People move a panel by dragging its tab onto a dock target or onto Float. The panel menu on every tab bar and floating window does the same without dragging.
- Docks resize at their inner edge. The layout is saved and restored; "Reset Layout" is always in the Window menu.

## Drag and drop

- Things can be dragged wherever that is the natural way to say "put this there": an asset onto a material field, an object onto a new parent, a tab onto another dock, a file onto the asset list.
- A target lights up only for what it accepts, with a dashed `accent` outline, and says what a drop will do. Nothing else reacts.
- Dragging is never the only way. Every drop has a picker, a menu command or a paste that does the same.
- A drop is a single undo step.

## Windows over the game

- Docked `EditorPanel`s frame the game; floating `EditorWindow`s sit on it. Use a Window for something glanced at or used briefly (stats, a tweak panel, the assistant), and dock anything used constantly.
- A Window is moved by its title bar, collapses to its title, and can be closed and reopened from the menu bar.
- Window titles are sentence case and not uppercased; Panel titles are uppercase. That is how the two are told apart.

## Assistant

The `EditorAssistant` connects the running game to an AI coding agent. These rules follow Apple's guidance on generative AI.

- Press the capture shortcut while playing (F1 for now): the game pauses, the frame is captured, then the assistant opens with the screenshot attached. The assistant is never in its own screenshot, and the game stays paused until Resume.
- People stay in control. Nothing is sent until they press Send. Everything that goes with a note is listed with a checkbox and its value: frame number and time, random seed, scene and camera, build commit, recent logs, and the input replay.
- Input can be recorded as events and replayed. A note sent while recording carries the events up to the paused frame, so the agent and QA reproduce the exact playthrough. Recording is a toggle in the toolbar's playback group and the Playback menu, and the status bar shows it with the word "Recording", the elapsed time and the event count.
- It is always labelled as AI, and says it can be wrong.
- While it works it names the step it is on, and can be stopped.
- Every change lists the files touched and the commit made, with "Roll back" beside it. Anything that cannot be rolled back asks first, in a `EditorDialog`.
- Notes can be queued during a playtest and sent together at the end.
- A note can be typed, spoken, or just marks on the screenshot (`EditorAnnotator`).
- When it fails it says what happened in plain words and offers Retry.
- Write to it and from it in the same plain voice as the rest of the editor. No exclamation marks, no sparkle icons, no special colour: AI features use the same tokens as everything else.

## Toolbars

These rules, and those for sidebars and menus below, follow Apple's Human Interface Guidelines, adapted to a docked editor.

- The toolbar holds the commands used all day, not every command. Everything in it also appears in the menu bar.
- Three zones. Leading: sidebar toggle, then the title. Centre: tools and playback. Trailing: search, then the one `primary` action.
- The title names the open scene ("Harbor") in under 15 characters. Never title the window with the editor's name.
- At most three groups in the centre, clustered by function and ordered by how often they are used.
- Prefer a plain icon with a tooltip for familiar commands. Icons carry no ring or box of their own; the Button is the container.
- Keep a text-labelled button apart from icon buttons, and two text buttons apart from each other, so they never read as one control.
- The bar stays neutral `bg-raised`; `accent` is for the primary action only. The pressed tool is `toggle-on`.

## Sidebars

The hierarchy and the asset tree are the editor's sidebars: `EditorPanel` with `EditorTreeRow`.

- People can hide a sidebar and get it back the way they expect: a toggle at the leading edge of the toolbar and a "Hide Sidebar" / "Show Sidebar" command in the View menu. Sidebars are shown by default.
- Group with disclosure rows, collapsed where content is long. Navigation trees (asset folders, settings categories) stay within two levels; the scene hierarchy may nest as deep as the scene does.
- Every row has an `EditorIcon` for its type. Icons take the row's text colour; do not colour-code them. A status colour on a row needs a status icon with it.
- Group and row labels are short: one or two words, no articles.
- Nothing essential sits at the bottom of a sidebar, where a short window hides it. Put add and search in the panel header.
- People can reorder, redock and resize sidebars; do not depend on a fixed width.

## Menus

- Menu titles and menu items use title-style capitalization: "Save As…", "Bake Lighting", "Add Component…". This is the one place the system does not use sentence case.
- Commands start with a verb and drop articles. An ellipsis means the command needs more input before it runs.
- Most used first. Separators divide groups; related commands stay together even when some are rare.
- A command that cannot run now is dimmed, not removed. A menu or submenu stays openable even when all its items are dimmed.
- Toggles show a checkmark ("Grid") or change their label ("Hide Sidebar" / "Show Sidebar"). Never list both states.
- Icons in menus are sparing: all items in a group or none, and never an icon that does not clearly mean the command.
- Submenus go one level deep and hold about five items. Split a menu that grows too long.
- Show every keyboard shortcut, right-aligned in mono.

## Iconography

The system has its own set of 63 interface icons, drawn for this editor: tools, playback, object and asset types, common commands and status. They follow the interface-icon guidance in Apple's Human Interface Guidelines; they are not SF Symbols. Use them through the `EditorIcon` component; the same shapes are in the Icons asset group as SVG files.

- **One simple shape per idea.** Use the familiar metaphor (magnifying glass for search, bin for delete, eye for visibility). No shading, no perspective except the `mesh` cube and `scene` layers.
- **One size, one weight.** 16px canvas, 1.25px round stroke, about 1.5px of padding, so an icon and the `label` text beside it carry the same weight. Never resize an icon for emphasis.
- **Optically centred.** Asymmetric shapes are nudged inside their canvas so they look centred; centre the 16px box and leave the artwork alone.
- **No selected variants.** The control shows selection with an `accent` fill and the icon turns `on-accent`. Do not swap to a filled icon.
- **Colour comes from the text.** Icons are `text` or `text-muted`. Only `success`, `warning`, `error` and `info` take a status colour, and always beside a word or count.
- **Always named.** An icon without visible text has an accessible label and a tooltip. An icon beside its own text label has none.
- **No letters in icons.** Axis letters live in `EditorVectorField`, not in icons.
- **One meaning each.** If no icon clearly fits a command, use a text label. Icon-only buttons are for tools and commands people already know (Move, Play, Add, Search); commands specific to this editor keep their words (Bake lighting, Build).
