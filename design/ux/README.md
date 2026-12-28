Bottlenose Labs UI/UX is the design system for everything Bottlenose Labs draws on a screen: the in-game editor used in development builds, the websites and web apps, and the interface players see in a shipped game. It is dark and quiet, so the thing being made or played is always the brightest and most colourful thing on screen.

## One system, three tiers

| | Editor | Web | Player |
|---|---|---|---|
| For | Developers, in development builds only | Visitors and users of sites and web apps | Players of a shipped game |
| Drawn by | The engine, over the running scene | Blazor with MudBlazor, in C# only | The engine |
| Density | 24px rows on a 4px grid | 16px text, pages that scroll | 24px text and 48px targets at 1080p |
| Motion | None | MudBlazor's defaults | Short and skippable |
| Where it is written down | This page and the components | [Web tier](web.md) | [Player tier](game.md) |

All three share the colours and what each colour means, IBM Plex Sans and IBM Plex Mono, the icon set, and the voice. Of the 51 components in this system, 47 are the editor tier, shown working in the Editor mockup, and 4 are the player's menus, shown on the Game menus page. The web tier is a MudBlazor theme. The rest of the player tier (HUD, diegetic UI) is a set of rules and a mockup.

## Shared rules

- **Blue is what you can act on next.** `accent` is focus, the one primary action and the highlight under the pointer.
- **Grey is what is already chosen.** `toggle-on` is anything selected or on. A checked checkbox or radio is the one exception and stays blue, following Apple.
- **Status needs a word or an icon.** `success`, `warning` and `error` never appear alone.
- **Numbers are data.** Values are set in mono so digits line up.
- **The logo is the only gradient.** The Bottlenose Labs dolphin keeps its blue gradient (`#2d388a` to `#00aeef`). Nothing else in any tier uses a gradient, and the logo gradient is not reused for buttons, headings or backgrounds. The Logo card under Brand has the sizes and rules; the files are under Assets.

## Editor principles

The rest of this page is about the editor tier.

- **The content is the hero.** Chrome stays neutral grey. Colour in the UI always means something: `accent` is what you can act on next (focus, the one primary action, the highlighted menu item), `toggle-on` is what is already selected or on, `axis-x`, `axis-y`, `axis-z` are the three world axes and nothing else, and `success`, `warning`, `error` are status and nothing else.
- **Dense, on a 4px grid.** Every gap and inset is a spacing token. Rows and controls are 24px tall with `label` text; panel headers and tabs are 28px; panels sit `space-1` apart on `bg-viewport`.
- **Depth by lightness, not shadow.** Three surfaces step up: `bg-viewport`, then `bg-panel`, then `bg-raised`. Docked panels have no shadows. Only surfaces that float (menus, dropdown lists, dialogs) take `shadow-float`, with a `border-strong` edge and `radius-lg`.
- **Numbers are data.** Anything a person reads as a value or scrubs with the mouse uses the `value` style in mono so digits line up.
- **No motion in the chrome.** Hover, selection, expand and collapse change instantly. Only the game moves. The exceptions are a `ProgressBar` with no known length, a `Spinner`, and the countdown bar on a rich `Tooltip` before it locks, which move to show work or time is passing and hold still when the system asks for reduced motion.
- **Opaque over the game.** Every editor surface is a solid colour. Nothing is translucent or blurred, so text stays legible over any frame.
- **Development builds only.** The whole editor is a development tool. None of it ships to players, so nothing in it needs a "dev" label.

## Using the tokens

- Text is `text` or `text-muted` on any of the three surfaces. On an `accent` fill, text is `on-accent`.
- `divider` separates rows and sections. A control that needs a visible edge uses `border-strong`.
- Focus is a solid `accent` outline. On a `toggle-on` fill the focus outline is `bg-viewport`; on an `accent` fill it is `text`.
- Anything selected or on is a `toggle-on` fill with `on-toggle` content: selected rows in trees, lists and tables, the chosen segment, a pressed toggle button, a filter chip, the chosen day. It is a state, not an invitation, so it never uses `accent`.
- The item under the pointer in a menu or suggestion list is an `accent` fill: it is what will happen on click or Enter.
- An action that destroys data is a `danger` Button: an ordinary button with its label in `error`. It is never filled and never `primary`.
- A field with an invalid value is outlined in `error`, with the reason beneath it.
- A `Badge` is the only place a status colour fills a shape, with `on-status` text.
- Axis colours never appear without their letter: write "X", "Y", "Z" beside the colour so the axis is readable without colour vision.
- A count that belongs to a status takes that status's colour: the error count on a filter chip or tab is an `error` badge, warnings a `warning` badge. Info and everything else stay neutral.
- Status colours never appear without a word or icon: "OK", "WARN", "ERROR" in the console, a count beside a mark in the status bar. Do not fill large areas with them.
- `radius-sm` for things inside panels, `radius-md` for buttons, tabs and panels, `radius-lg` only for surfaces that float.

## Components

Fifty-one components ship in the bundle as `window.Bottlenose`. Read each one's guidelines before using it.

- Basics: `Icon`, `Button`, `SegmentedControl`, `Tooltip`.
- Inputs: `Checkbox`, `RadioGroup`, `TextField`, `NumberScrubber`, `VectorField`, `Slider`, `Dropdown`, `Autocomplete`, `ListBox`, `ColorField`, `DateField`.
- Drag and drop: `DragSource`, `DropTarget`, `DropZone`.
- Layout: `DockLayout`, `Panel`, `Window`, `TabBar`, `Toolbar`, `Form`, `Field`, `Separator`, `Breadcrumbs`.
- Menus and popups: `MenuBar`, `Menu`, `ContextMenu`, `Popover`.
- Data: `TreeRow`, `Table`, `Timeline`, `Plot`, `Chip`.
- Status: `ProgressBar`, `Spinner`, `Badge`, `Notice`, `HotReload`.
- Interruptions: `Dialog`.
- Editor panels: `Console`, `Diagnostics`, `AssetBrowser`, `Assistant`, `Annotator`.
- Player menus, for the player tier only: `GameScreen`, `GameMenu`, `GameDialog`, `GameKey`.

`EditorMockup` is a test page, not a component: a full editor window built only from these and the tokens. `GameMenus` is the same for the player's menus.

## Choosing a control

- One on/off option: `Checkbox`. An on/off state in a toolbar: a `pressed` Button. One tool or mode out of a few: `SegmentedControl`.
- One of two to five options that are all worth seeing: `RadioGroup`. One of up to a dozen: `Dropdown`. One of very many, found by typing: `Autocomplete`. One or several of many named things: `ListBox`.
- A number with no natural limits, or where the exact digit matters: `NumberScrubber`. A number inside a fixed range, set by feel: `Slider`, always horizontal with the minimum on the left.
- Three numbers that are one vector: `VectorField`. A colour: `ColorField`.
- Every property is a `Field`: label left, control right, 24px tall. Fields go in a `Form`, which gives them one label column and one control column so everything lines up.
- A field's rules go in its `Field` `hint`; a broken rule shows as its `error`, under the control.
- A few related settings behind a button: `Popover`. More than about six controls, or something to keep open: `Window`.
- Every icon-only Button has a `Tooltip` with the command's name and shortcut.
- Long work shows a `ProgressBar` with a real percentage whenever one is known, and a label that names the step. A `Spinner` is for small things with no known length.
- Status that people should see but need not answer is a `Notice` in the panel it concerns, or a `Badge` on the tab that holds it. There are no toasts: nothing appears and vanishes on a timer.
- A `Dialog` interrupts only for a decision that cannot be undone. Its buttons name the action; never "Yes", "No" or "OK". Cancel is on the left and the action on the right. A destructive action is a `danger` Button, never `primary`, and such a dialog has no default button. Information that needs no decision goes in the console or status bar.
- Lists and tables keep the selected row highlighted. Multi-column tables alternate row shades.

## Console and Diagnostics

- The `Console` is where people type: commands with their results, and chat with others in the session. `Diagnostics` is where the engine reports: errors, warnings and information. They are separate panels, so a flood of warnings never buries a conversation or a command's answer.
- In the Console, commands and chat share one input with the mode always shown beside it. Nothing typed as chat is ever run. Commands complete with Tab and recall with Up; an unknown command gets an error line, not silence.
- Console chat has channels and @mentions. A line that mentions you is raised and marked with a dot.
- In Diagnostics, every line has a time, a level shown as icon and word, and where it came from. A line opens to its detail, with Copy, Open source and Ask assistant.
- The tab that holds Diagnostics carries a `Badge` with the error count.

## Assets

- Assets have two forms: the raw file people edit, and the cooked form the game loads. `AssetBrowser` shows both and whether they match.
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
- **One place reports it.** The `HotReload` control in the status bar. There are no toasts.
- **Success is quiet and brief.** One line for 5 seconds. Successful reloads are not written to Diagnostics.
- **Failure is loud and lasting.** The status bar count stays in `error` until the asset reloads cleanly, and Diagnostics gets one entry with the file and line. The game keeps running the last good version, and the entry says which one.
- **Fixing it clears it.** Saving a corrected file retries by itself. Nobody has to dismiss anything.
- **Batches are one event.** When many files change at once, such as after switching branch, report "Reloading 42" and then "Reloaded 42 assets · 3.1 s", with a `ProgressBar` while it runs.
- **Say when it cannot swap.** An asset that can only load on the next run says "Reloads on next run". One that must wait for Stop says "Waiting to reload". Neither is an error.
- **Off means off.** With hot reload off, nothing is swapped in. Changed assets are counted as waiting, and "Reload now" applies them on demand.
- **Menu and shortcut.** Assets ▸ Hot Reload is a checked item. Assets ▸ Reload Changed Assets is `Ctrl+R`.
- **Words.** "Reloaded", "Failed to reload", "Waiting". Not "hot-swapped", "live-linked" or "synced".

## Docking

- `DockLayout` holds the editor together: tabbed docks on the left, right and bottom of the game view, and floating windows over it.
- People move a panel by dragging its tab onto a dock target or onto Float. The panel menu on every tab bar and floating window does the same without dragging.
- Docks resize at their inner edge. The layout is saved and restored; "Reset Layout" is always in the Window menu.

## Drag and drop

- Things can be dragged wherever that is the natural way to say "put this there": an asset onto a material field, an object onto a new parent, a tab onto another dock, a file onto the asset list.
- A target lights up only for what it accepts, with a dashed `accent` outline, and says what a drop will do. Nothing else reacts.
- Dragging is never the only way. Every drop has a picker, a menu command or a paste that does the same.
- A drop is a single undo step.

## Windows over the game

- Docked `Panel`s frame the game; floating `Window`s sit on it. Use a Window for something glanced at or used briefly (stats, a tweak panel, the assistant), and dock anything used constantly.
- A Window is moved by its title bar, collapses to its title, and can be closed and reopened from the menu bar.
- Window titles are sentence case and not uppercased; Panel titles are uppercase. That is how the two are told apart.

## Assistant

The `Assistant` connects the running game to an AI coding agent. These rules follow Apple's guidance on generative AI.

- Press the capture shortcut while playing (F1 for now): the game pauses, the frame is captured, then the assistant opens with the screenshot attached. The assistant is never in its own screenshot, and the game stays paused until Resume.
- People stay in control. Nothing is sent until they press Send. Everything that goes with a note is listed with a checkbox and its value: frame number and time, random seed, scene and camera, build commit, recent logs, and the input replay.
- Input can be recorded as events and replayed. A note sent while recording carries the events up to the paused frame, so the agent and QA reproduce the exact playthrough. Recording is a toggle in the toolbar's playback group and the Playback menu, and the status bar shows it with the word "Recording", the elapsed time and the event count.
- It is always labelled as AI, and says it can be wrong.
- While it works it names the step it is on, and can be stopped.
- Every change lists the files touched and the commit made, with "Roll back" beside it. Anything that cannot be rolled back asks first, in a `Dialog`.
- Notes can be queued during a playtest and sent together at the end.
- A note can be typed, spoken, or just marks on the screenshot (`Annotator`).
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

The hierarchy and the asset tree are the editor's sidebars: `Panel` with `TreeRow`.

- People can hide a sidebar and get it back the way they expect: a toggle at the leading edge of the toolbar and a "Hide Sidebar" / "Show Sidebar" command in the View menu. Sidebars are shown by default.
- Group with disclosure rows, collapsed where content is long. Navigation trees (asset folders, settings categories) stay within two levels; the scene hierarchy may nest as deep as the scene does.
- Every row has an `Icon` for its type. Icons take the row's text colour; do not colour-code them. A status colour on a row needs a status icon with it.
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

## Voice

Labels are short and sentence case: "Cast shadows", "Bake lighting", "Add component". Menu items are the exception and use title-style capitalization. Panel titles are uppercase in `panel-title`. Name the thing and the action, not the mechanism: "Reimport 3 assets", not "Process pending queue". Errors say what failed and what to do next: "Crane_01: material slot 2 is empty. Assign a material or remove the slot."

## Fonts

IBM Plex Sans for interface text and IBM Plex Mono for values. The font files that DNA cooks are in `assets/Fonts`, as IBM publishes them in [IBM/plex](https://github.com/IBM/plex) under the SIL Open Font License 1.1, whose text is beside them. IBM Plex Sans Regular and SemiBold and IBM Plex Mono Regular are there, the ones that the `Ui`'s text styles use. Another weight comes with the first component that the `Ui` draws with it.

## Iconography

The system has its own set of 63 interface icons, drawn for this editor: tools, playback, object and asset types, common commands and status. They follow the interface-icon guidance in Apple's Human Interface Guidelines; they are not SF Symbols. Use them through the `Icon` component; the same shapes are in the Icons asset group as SVG files.

- **One simple shape per idea.** Use the familiar metaphor (magnifying glass for search, bin for delete, eye for visibility). No shading, no perspective except the `mesh` cube and `scene` layers.
- **One size, one weight.** 16px canvas, 1.25px round stroke, about 1.5px of padding, so an icon and the `label` text beside it carry the same weight. Never resize an icon for emphasis.
- **Optically centred.** Asymmetric shapes are nudged inside their canvas so they look centred; centre the 16px box and leave the artwork alone.
- **No selected variants.** The control shows selection with an `accent` fill and the icon turns `on-accent`. Do not swap to a filled icon.
- **Colour comes from the text.** Icons are `text` or `text-muted`. Only `success`, `warning`, `error` and `info` take a status colour, and always beside a word or count.
- **Always named.** An icon without visible text has an accessible label and a tooltip. An icon beside its own text label has none.
- **No letters in icons.** Axis letters live in `VectorField`, not in icons.
- **One meaning each.** If no icon clearly fits a command, use a text label. Icon-only buttons are for tools and commands people already know (Move, Play, Add, Search); commands specific to this editor keep their words (Bake lighting, Build).
