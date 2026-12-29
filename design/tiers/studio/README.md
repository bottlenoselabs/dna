# Studio tier

> **For:** Everyone making the game, technical or not, on the desktop. **Components:** 47, all named `Studio…`. **Shared rules and tokens:** [foundations](../../foundations/README.md).

## In this folder

| Path | What it holds |
|---|---|
| `README.md` | This page: the tier's rules |
| `components/` | One file per component: when to use it, the rules, its props |
| `previews/` | Every component and the mockup, working. Open `previews/index.html` in a browser |
| [`reference/`](reference/README.md) | The components as working React. For behaviour and measurements only; the engine draws the real thing |
| [`coming-from-dear-imgui.md`](coming-from-dear-imgui.md) | Which Studio component replaces which Dear ImGui widget |

## Components, in build order

1. **Foundations:** [`StudioIcon`](components/StudioIcon.md)
2. **Actions:** [`StudioButton`](components/StudioButton.md), [`StudioSegmentedControl`](components/StudioSegmentedControl.md)
3. **Inputs:** [`StudioCheckbox`](components/StudioCheckbox.md), [`StudioRadioGroup`](components/StudioRadioGroup.md), [`StudioTextField`](components/StudioTextField.md), [`StudioNumberScrubber`](components/StudioNumberScrubber.md), [`StudioVectorField`](components/StudioVectorField.md), [`StudioSlider`](components/StudioSlider.md), [`StudioDropdown`](components/StudioDropdown.md), [`StudioAutocomplete`](components/StudioAutocomplete.md), [`StudioListBox`](components/StudioListBox.md), [`StudioColorField`](components/StudioColorField.md), [`StudioDateField`](components/StudioDateField.md), [`StudioDropZone`](components/StudioDropZone.md)
4. **Layout:** [`StudioForm`](components/StudioForm.md), [`StudioField`](components/StudioField.md), [`StudioSeparator`](components/StudioSeparator.md), [`StudioToolbar`](components/StudioToolbar.md), [`StudioDockLayout`](components/StudioDockLayout.md), [`StudioPanel`](components/StudioPanel.md), [`StudioWindow`](components/StudioWindow.md), [`StudioTabBar`](components/StudioTabBar.md), [`StudioBreadcrumbs`](components/StudioBreadcrumbs.md)
5. **Menus:** [`StudioMenu`](components/StudioMenu.md), [`StudioMenuBar`](components/StudioMenuBar.md), [`StudioContextMenu`](components/StudioContextMenu.md), [`StudioPopover`](components/StudioPopover.md)
6. **Data:** [`StudioTreeRow`](components/StudioTreeRow.md), [`StudioTable`](components/StudioTable.md), [`StudioTimeline`](components/StudioTimeline.md), [`StudioPlot`](components/StudioPlot.md), [`StudioChip`](components/StudioChip.md)
7. **Feedback:** [`StudioHotReload`](components/StudioHotReload.md), [`StudioProgressBar`](components/StudioProgressBar.md), [`StudioSpinner`](components/StudioSpinner.md), [`StudioBadge`](components/StudioBadge.md), [`StudioNotice`](components/StudioNotice.md), [`StudioTooltip`](components/StudioTooltip.md), [`StudioDialog`](components/StudioDialog.md)
8. **Drag and drop:** [`StudioDragSource`](components/StudioDragSource.md), [`StudioDropTarget`](components/StudioDropTarget.md)
9. **Panels:** [`StudioConsole`](components/StudioConsole.md), [`StudioDiagnostics`](components/StudioDiagnostics.md), [`StudioAssetBrowser`](components/StudioAssetBrowser.md)
10. **Assistant:** [`StudioAssistant`](components/StudioAssistant.md), [`StudioAnnotator`](components/StudioAnnotator.md)

Mockup: `previews/StudioMockup.html`.

---

Studio is the desktop app the team uses to build the game: it runs beside the game, connects to it, and is where assets are created and changed and where the AI assistant works. "The team" is everyone making the game, and many of them are not technical: designers, artists, writers, product owners and managers use Studio alongside programmers. Its components are all named `Studio…`.

Studio is drawn by the engine, like the game. How to render a desktop app of this size efficiently (retained layout, partial redraw, text caching, many windows) is still being researched; nothing on this page depends on the answer. The React code in this system is a reference for behaviour, not the implementation.

## Who uses Studio

Studio is for developers in the wide sense: anyone who helps make the game. Do not assume the person can read code, knows the engine, or has used a game editor before.

| Person | Comes to Studio to |
|---|---|
| Programmer | Change code and data, with or without the assistant; debug |
| Designer | Tune values, build levels, try an idea by asking the assistant |
| Artist | Bring in and adjust assets, see them in the game |
| Product owner, manager | Play the current build, leave notes on what they see, check what changed |

What that means for everything in Studio:

- **Plain words first.** Labels name the thing as the team says it: "Jump height", not `m_jumpImpulse`. The technical name, path or ID may follow in `text-muted` or sit in a tooltip, where a programmer can find it and nobody else has to read it.
- **Nothing needs code.** Every task a non-programmer has (change a value, place an object, replace an asset, leave a note) can be done with controls or by asking the assistant. Code is one way in, never the only one.
- **The assistant is a first-class path.** For many people, describing what they want is how they will make a change. It says what it did in plain words, lists what it touched, and can be rolled back, so trying something is safe.
- **Errors say what to do.** A message says what went wrong and the next step, without a stack trace or error code in the first line. The detail is one click away, with "Copy" and "Ask assistant".
- **Safe to explore.** Everything can be undone. Anything that cannot be undone asks first and says what will be lost. Looking never changes anything.
- **Show the result, not the mechanism.** "Reloaded 3 assets", not "Cook queue flushed". Progress names the thing being worked on.
- **Depth is opt-in.** Panels open at the level most people need. Raw values, logs, IDs and advanced settings are there, behind a disclosure, a tab or Diagnostics. Do not hide them from programmers; do not put them in front of everyone.
- **Density still holds.** Studio stays compact, at 24px rows. Clarity comes from words and grouping, not from making things bigger.

When a design choice trades a programmer's speed against a newcomer's understanding, keep the fast path as a shortcut and make the understandable path the visible one.

## Principles

The rest of this page is about Studio tier.

- **The content is the hero.** Chrome stays neutral grey. Colour in the UI always means something: `accent` is what you can act on next (focus, the one primary action, the highlighted menu item), `toggle-on` is what is already selected or on, `axis-x`, `axis-y`, `axis-z` are the three world axes and nothing else, and `success`, `warning`, `error` are status and nothing else.
- **Dense, on a 4px grid.** Every gap and inset is a spacing token. Rows and controls are 24px tall with `label` text; panel headers and tabs are 28px; panels sit `space-1` apart on `bg-viewport`.
- **Depth by lightness, not shadow.** Three surfaces step up: `bg-viewport`, then `bg-panel`, then `bg-raised`. Docked panels have no shadows. Only surfaces that float (menus, dropdown lists, dialogs) take `shadow-float`, with a `border-strong` edge and `radius-lg`.
- **Numbers are data.** Anything a person reads as a value or scrubs with the mouse uses the `value` style in mono so digits line up.
- **No motion in the chrome.** Hover, selection, expand and collapse change instantly. Only the game moves. The exceptions are a `StudioProgressBar` with no known length, a `StudioSpinner`, and the countdown bar on a rich `StudioTooltip` before it locks, which move to show work or time is passing and hold still when the system asks for reduced motion.
- **Opaque.** Every Studio surface is a solid colour. Nothing is translucent or blurred.
- **A desktop app, not part of the game.** Studio runs beside the game and connects to it. Nothing in Studio ships to players. What a developer needs on the game's own screen belongs to the [Dev tier](../dev/README.md).
- **Mouse and keyboard.** Studio assumes both. Every command is in the menu bar and has a keyboard path.

## Using the tokens in Studio

These add to the shared token rules.

- Text is `text` or `text-muted` on any of the three surfaces. On an `accent` fill, text is `on-accent`.
- `divider` separates rows and sections. A control that needs a visible edge uses `border-strong`.
- Focus is a solid `accent` outline. On a `toggle-on` fill the focus outline is `bg-viewport`; on an `accent` fill it is `text`.
- Anything selected or on is a `toggle-on` fill with `on-toggle` content: selected rows in trees, lists and tables, the chosen segment, a pressed toggle button, a filter chip, the chosen day. It is a state, not an invitation, so it never uses `accent`.
- The item under the pointer in a menu or suggestion list is an `accent` fill: it is what will happen on click or Enter.
- An action that destroys data is a `danger` Button: an ordinary button with its label in `error`. It is never filled and never `primary`.
- A field with an invalid value is outlined in `error`, with the reason beneath it.
- A `StudioBadge` is the only place a status colour fills a shape, with `on-status` text.
- Axis colours never appear without their letter: write "X", "Y", "Z" beside the colour so the axis is readable without colour vision.
- A count that belongs to a status takes that status's colour: the error count on a filter chip or tab is an `error` badge, warnings a `warning` badge. Info and everything else stay neutral.
- Status colours never appear without a word or icon: "OK", "WARN", "ERROR" in the console, a count beside a mark in the status bar. Do not fill large areas with them.
- `radius-sm` for things inside panels, `radius-md` for buttons, tabs and panels, `radius-lg` only for surfaces that float.

## Choosing a control

- One on/off option: `StudioCheckbox`. An on/off state in a toolbar: a `pressed` Button. One tool or mode out of a few: `StudioSegmentedControl`.
- One of two to five options that are all worth seeing: `StudioRadioGroup`. One of up to a dozen: `StudioDropdown`. One of very many, found by typing: `StudioAutocomplete`. One or several of many named things: `StudioListBox`.
- A number with no natural limits, or where the exact digit matters: `StudioNumberScrubber`. A number inside a fixed range, set by feel: `StudioSlider`, always horizontal with the minimum on the left.
- Three numbers that are one vector: `StudioVectorField`. A colour: `StudioColorField`.
- Every property is a `StudioField`: label left, control right, 24px tall. Fields go in a `StudioForm`, which gives them one label column and one control column so everything lines up.
- A field's rules go in its `StudioField` `hint`; a broken rule shows as its `error`, under the control.
- A few related settings behind a button: `StudioPopover`. More than about six controls, or something to keep open: `StudioWindow`.
- Every icon-only Button has a `StudioTooltip` with the command's name and shortcut.
- Long work shows a `StudioProgressBar` with a real percentage whenever one is known, and a label that names the step. A `StudioSpinner` is for small things with no known length.
- Status that people should see but need not answer is a `StudioNotice` in the panel it concerns, or a `StudioBadge` on the tab that holds it. There are no toasts: nothing appears and vanishes on a timer.
- A `StudioDialog` interrupts only for a decision that cannot be undone. Its buttons name the action; never "Yes", "No" or "OK". Cancel is on the left and the action on the right. A destructive action is a `danger` Button, never `primary`, and such a dialog has no default button. Information that needs no decision goes in the console or status bar.
- Lists and tables keep the selected row highlighted. Multi-column tables alternate row shades.

## Docking

- `StudioDockLayout` holds Studio together: tabbed docks on the left, right and bottom of the game view, and floating windows over it.
- People move a panel by dragging its tab onto a dock target or onto Float. The panel menu on every tab bar and floating window does the same without dragging.
- Docks resize at their inner edge. The layout is saved and restored; "Reset Layout" is always in the Window menu.

## Floating windows

- Docked `StudioPanel`s frame the game view; floating `StudioWindow`s sit over the workspace. Use a Window for something glanced at or used briefly (stats, a tweak panel, the assistant), and dock anything used constantly.
- A Window is moved by its title bar, collapses to its title, and can be closed and reopened from the menu bar.
- Window titles are sentence case and not uppercased; Panel titles are uppercase. That is how the two are told apart.

## Toolbars

These rules, and those for sidebars and menus below, follow Apple's Human Interface Guidelines, adapted to a docked desktop app.

- The toolbar holds the commands used all day, not every command. Everything in it also appears in the menu bar.
- Three zones. Leading: sidebar toggle, then the title. Centre: tools and playback. Trailing: search, then the one `primary` action.
- The title names the open scene ("Harbor") in under 15 characters. Never title the window with Studio's name.
- At most three groups in the centre, clustered by function and ordered by how often they are used.
- Prefer a plain icon with a tooltip for familiar commands. Icons carry no ring or box of their own; the Button is the container.
- Keep a text-labelled button apart from icon buttons, and two text buttons apart from each other, so they never read as one control.
- The bar stays neutral `bg-raised`; `accent` is for the primary action only. The pressed tool is `toggle-on`.

## Sidebars

The hierarchy and the asset tree are Studio's sidebars: `StudioPanel` with `StudioTreeRow`.

- People can hide a sidebar and get it back the way they expect: a toggle at the leading edge of the toolbar and a "Hide Sidebar" / "Show Sidebar" command in the View menu. Sidebars are shown by default.
- Group with disclosure rows, collapsed where content is long. Navigation trees (asset folders, settings categories) stay within two levels; the scene hierarchy may nest as deep as the scene does.
- Every row has a `StudioIcon` for its type. Icons take the row's text colour; do not colour-code them. A status colour on a row needs a status icon with it.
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

## Drag and drop

- Things can be dragged wherever that is the natural way to say "put this there": an asset onto a material field, an object onto a new parent, a tab onto another dock, a file onto the asset list.
- A target lights up only for what it accepts, with a dashed `accent` outline, and says what a drop will do. Nothing else reacts.
- Dragging is never the only way. Every drop has a picker, a menu command or a paste that does the same.
- A drop is a single undo step.

## Assets

- Assets have two forms: the raw file people edit, and the cooked form the game loads. `StudioAssetBrowser` shows both and whether they match.
- State is always words with an icon: "Cooked", "Raw changed", "Not cooked", "Cooking 42%", "Waiting to reload", or why it failed.
- A failed cook never removes the working asset from the game.

## Hot reload

Hot reload means: save a raw file in any tool, and the running game shows the change without a restart. Studio's job is to stay out of the way and still leave no doubt about what happened.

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
- **One place reports it.** The `StudioHotReload` control in the status bar. There are no toasts.
- **Success is quiet and brief.** One line for 5 seconds. Successful reloads are not written to Diagnostics.
- **Failure is loud and lasting.** The status bar count stays in `error` until the asset reloads cleanly, and Diagnostics gets one entry with the file and line. The game keeps running the last good version, and the entry says which one.
- **Fixing it clears it.** Saving a corrected file retries by itself. Nobody has to dismiss anything.
- **Batches are one event.** When many files change at once, such as after switching branch, report "Reloading 42" and then "Reloaded 42 assets · 3.1 s", with a `StudioProgressBar` while it runs.
- **Say when it cannot swap.** An asset that can only load on the next run says "Reloads on next run". One that must wait for Stop says "Waiting to reload". Neither is an error.
- **Off means off.** With hot reload off, nothing is swapped in. Changed assets are counted as waiting, and "Reload now" applies them on demand.
- **Menu and shortcut.** Assets ▸ Hot Reload is a checked item. Assets ▸ Reload Changed Assets is `Ctrl+R`.
- **Words.** "Reloaded", "Failed to reload", "Waiting". Not "hot-swapped", "live-linked" or "synced".

## Console and Diagnostics

- The `StudioConsole` is where people type: commands with their results, and chat with others in the session. `StudioDiagnostics` is where the engine reports: errors, warnings and information. They are separate panels, so a flood of warnings never buries a conversation or a command's answer.
- In the Console, commands and chat share one input with the mode always shown beside it. Nothing typed as chat is ever run. Commands complete with Tab and recall with Up; an unknown command gets an error line, not silence.
- Console chat has channels and @mentions. A line that mentions you is raised and marked with a dot.
- In Diagnostics, every line has a time, a level shown as icon and word, and where it came from. A line opens to its detail, with Copy, Open source and Ask assistant.
- The tab that holds Diagnostics carries a `StudioBadge` with the error count.

## Assistant

The `StudioAssistant` connects the running game to an AI coding agent. These rules follow Apple's guidance on generative AI.

- Press the capture shortcut (F1 for now): the connected game pauses, the frame is captured, then the assistant opens in Studio with the screenshot attached. The assistant is never in its own screenshot, and the game stays paused until Resume.
- People stay in control. Nothing is sent until they press Send. Everything that goes with a note is listed with a checkbox and its value: frame number and time, random seed, scene and camera, build commit, recent logs, and the input replay.
- Input can be recorded as events and replayed. A note sent while recording carries the events up to the paused frame, so the agent and QA reproduce the exact playthrough. Recording is a toggle in the toolbar's playback group and the Playback menu, and the status bar shows it with the word "Recording", the elapsed time and the event count.
- It is always labelled as AI, and says it can be wrong.
- While it works it names the step it is on, and can be stopped.
- Every change lists the files touched and the commit made, with "Roll back" beside it. Anything that cannot be rolled back asks first, in a `StudioDialog`.
- Notes can be queued during a playtest and sent together at the end.
- A note can be typed, spoken, or just marks on the screenshot (`StudioAnnotator`).
- When it fails it says what happened in plain words and offers Retry.
- Write to it and from it in the same plain voice as the rest of Studio. No exclamation marks, no sparkle icons, no special colour: AI features use the same tokens as everything else.

## What Studio leaves to the Dev tier

- Anything read while playing on the game's own screen: frame time, stats, the profiler. Studio may show the same numbers in a panel, but the overlay is `Dev…`.
- Anything that must work with only a controller.
