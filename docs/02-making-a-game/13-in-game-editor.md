# In-game editor

DNA Editor is a menu bar, a toolbar and windows around the game for the people making it, not its players. They show how the game is doing while it runs and let them change it. F1 shows or hides the editor.

## Showing it

The in-game editor is a [plugin](14-plugins.md#loading-them). A game that starts its plugins has it when its project file lists it:

```xml
<ItemGroup>
  <Plugin Include="../../production/plugins/Dna.Editor/Dna.Editor.csproj" />
</ItemGroup>
```

## Playing and editing

While the editor is shown, the mouse and the keyboard are either the game's, to play it, or the editor's, to edit it. The game runs on in both.

- **To switch,** press the key under Escape, which is `` ` `` on a US keyboard, or use the toolbar's first button. In a text field, the key types instead. Escape goes back to the game, and so does hiding the editor.
- **While editing,** the game's part of the screen has an outline, and the mouse there is for the editor's tools, such as [painting a map](16-engine-2d.md#editing-a-map).

`HasInput` is `true` while editing. The game then ignores its input, and lets go of what's held:

```csharp
var isForUi = plugins.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent);
if (isForUi || plugins.HasInput)
{
    continue;
}
```

## The game's part of the screen

`plugins.Show` returns the part of the screen that the editor leaves for the game, in pixels, or the whole screen while it's hidden. The game draws its image there, then its Ui on the whole screen:

```csharp
commands.BeginRenderPass(renderPass);
commands.SetViewport(gameArea);
renderer.Draw(commands, world, camera, stepFraction);
commands.SetViewport(GpuViewport.Create(renderTarget));
Ui.Draw(commands);
commands.EndRenderPass();
```

- **The camera's shape** comes from `gameArea.Size`, not from the render target.
- **The mouse's place in the image** is its position minus `gameArea.Position`. Input comes before `Show`, so the game keeps the last frame's `gameArea` for it.

## The game's own windows

A game's windows are in [a plugin of its own](14-plugins.md#a-games-own-plugin), whose `Host` is the editor and whose project references `Dna.Editor.csproj`. Its `Show` adds them, with [`EditorUi`'s widgets](10-ui.md#widgets), such as checkboxes for its settings or buttons for cheats:

```csharp
if (EditorUi.IsReady && host.BeginWindow("Cheats"u8))
{
    if (EditorUi.Button("Give 100 gold"u8))
    {
        gold += 100;
    }

    host.EndWindow();
}
```

The Window menu lists each one by its title. It's closed at first, and opens as a tab at the right. `BeginWindow` returns `false` while it's closed or collapsed, another tab is chosen, or the editor is hidden. Then there's no `EndWindow`.

`EditorUi.IsReady` is `false` while only one of the two libraries was [swapped for a new build](14-plugins.md#changing-one-while-the-game-runs), and `EditorUi` can't be used then.

## The game's own commands

In its `Show`, the game's plugin asks each frame whether one of its commands was typed in the [Console](#windows), and answers it:

```csharp
if (host.Command("spawn"u8, "count"u8, out var arguments))
{
    if (arguments.TryGetInteger(0, out var count))
    {
        SpawnEnemies(count);
        host.CommandReply("Spawned {0}"u8, count);
    }
    else
    {
        host.CommandError("Type how many enemies, such as spawn 5"u8);
    }
}
```

- **Asking is what adds the command.** `help` lists it as `spawn <count>`, and Tab completes it.
- **Its parameters** are their names, with a space between them. A command that takes none is `Command("heal"u8)`.
- **`arguments`** has the words typed after the name: `GetWord`, `TryGetInteger`, their `Count`, and all of them as `Text`. The Console answers itself when there are more than the command takes.

## Shapes in the world

`DebugDraw` draws lines and triangles in the world, over the game's image and under its windows, to show what players don't see, such as [collision](16-engine-2d.md#seeing-collision). A game initializes it, as it does the [Ui](10-ui.md), and draws it before the Ui. The game or its plugins add the shapes:

```csharp
DebugDraw.Initialize(GpuFormat.Bgra8Srgb);

DebugDraw.AddLine(start, end, color);
DebugDraw.AddTriangle(first, second, third, color);

renderer.Draw(commands, world, camera, stepFraction);
DebugDraw.Draw(commands, camera.GetWorldToClip(), imageSize);
Ui.Draw(commands);
```

- **Positions are in the world.** `Draw` takes the matrix from the world to the image, such as a [`Camera`](16-engine-2d.md#the-camera)'s, and the image's size in pixels.
- **A line is as thick however near the camera is,** and lines are drawn over triangles.
- **Colors are in sRGB,** and a color's alpha is how much of it covers what's under it.
- **`Draw` draws what was added since the last `Draw`,** then forgets it. So a game adds shapes in the frame that draws them.
- **A frame has up to 16,384 lines and 8,192 triangles.** The rest are left out, and the log warns once. `DebugDrawOptions` gives `DebugDraw.Initialize` more, as `UiOptions` does for the Ui.

## The menu bar

While the editor is shown, its [menu bar](10-ui.md#menus) is across the top of the screen, and the game's windows stay under it.

- **Playback** changes the [clock](03-time.md) that the game gives `Show`:
  - Pause pauses it, and Step Forward pauses it and adds one step. Frames go on while it's paused, so the camera and the Ui still move.
  - Its speed goes from 1/16 to 256 times real time.
  - The last line is its speed, steps and game time.
  - Start Profiling starts the [profiler](15-profiler.md), as Record does in the Performance window.
- **Window** opens and closes the editor's [windows](#windows), then the game's. Reset Layout puts them all back as they were at first.
- **Object**'s Destroy Entity… destroys the selected entity, after a [dialog](10-ui.md#dialogs) asks.
- **View**'s Hide Editor hides the editor, as F1 does.
- **Edit**'s Edit the Game switches between [playing and editing](#playing-and-editing).
- **File, Edit and Help** have commands still to come, dimmed.

## The toolbar

Under the menu bar are the commands used most, which are in the menus too: Edit the Game, Pause, Step Forward, and Profile, which starts and stops the profiler. A button that's on is filled.

## Hot Reload

While the game runs, Hot Reload [cooks the assets](09-assets.md#watching-while-a-game-runs) that change, and builds the [code](14-plugins.md#changing-one-while-the-game-runs) that does. The status bar, at the bottom of the screen, says how it's going:

- **Reloaded:** the game has the new asset. It shows for five seconds.
- **Failed to reload:** an asset didn't cook, so the game keeps the one from before. It shows until the asset cooks.
- **Building code:** the game gets it soon.
- **Code failed:** it didn't compile, so the game keeps what it has. Its errors are in [Diagnostics](#windows).
- **No change: may need a full build:** none of the game's libraries changed. What the game runs itself, such as a system's constructor, needs the whole game to be built.

A click on it opens a switch for Hot Reload, the last eight reloads, and Show, which goes to what failed.

## Windows

The windows are tabs in [docks](10-ui.md#docks) around the game: Entities at the left, Performance, Memory, Diagnostics, Console and Assets at the bottom, and Ui Settings and the game's at the right. Only Entities is open at first. A dock without an open window isn't there, and the game gets its place.

- **To resize a dock,** drag its inner edge.
- **To move a window,** drag its tab to another dock or to Float, or choose the place in its Move menu.
- **The layout is kept** for the next start, in `Editor.layout` in the [game's folder](06-files.md#the-games-folder). A game that [records or replays its input](02-input.md#recording-and-replaying) starts with the first layout instead, and keeps none.

| Window | What it shows |
|---|---|
| Performance | Where a frame's time goes, from the [profiler](15-profiler.md): the last frames' times, against the frame's budget, then its blocks, jobs and workers. Its Filters button shows only the blocks that went over their budget, or hides the blocks and jobs that took under 0.01 ms. A count on that button is how many blocks went over |
| Entities | A tree of every [world](12-entities.md#inspecting) that's alive, with its systems, singletons, tables and entities, and how many of each. Each entity is a row, with how many components it has, and a right click selects it and opens its menu, with Destroy Entity…. A search box over a world's entities shows those whose number, such as `#7`, or a component's name has its text. Go to finds a system or a singleton by its name. A system or singleton that's selected shows its fields under the tree, and an entity each of its components, to [edit](12-entities.md#inspecting) |
| Memory | How much of the [memory](01-game.md#memory-budgets) the game uses: how much of it the budgets give out and what's left or over, the last frames' use against it, each budget's limit, use and what it has left, in bytes and as a share of the limit, and its peak, and a list of the allocators with each one's use. The allocator that's selected shows its budget, use, peak, capacity, how many blocks it's lending, and how many times it allocated and freed. A count of blocks that only grows is a leak |
| Diagnostics | The errors of [code](#hot-reload) that didn't compile, which stay until it does, even after a clear, and the last lines of the [log](07-logging.md), the newest first, with their time, level, and the file and line that logged them. A line logged again and again is shown once, with a count. Its buttons show or hide errors, warnings and info, each with how many there were since the log was cleared, and clear it, and Filter shows the lines with its text in their message or file. A click on a line opens its whole message, with Copy. Its tab has a count of the errors |
| Console | A field to type commands into, and what each one answered, the newest first |
| Assets | The game's [assets](09-assets.md) as they were at the last cook, each with its state, the sizes of its raw and cooked files, and when it was cooked. Failed shows only those that didn't cook, and its tab has a count of them. A click on one shows why |
| Ui Settings | The [Ui](10-ui.md)'s sizes and colors, such as the gap between a label and its control, to change while the game runs. Changes last until the game stops. Copy Changes copies them as text, to put in DNA's code, and Reset puts DNA's own back |

In Console:

- **`help`** lists the commands: `pause`, `resume`, `step` and `profile`, as in [Playback](#the-menu-bar), `go`, which selects an entity by its number, such as `go #7`, and `clear`, which empties the Console. The [game's own](#the-games-own-commands) come after them.
- **Enter** runs what's typed, with or without a `/` before it, and Tab completes a command's name. Under the field are the commands that match.
- **Up and Down** bring back the commands entered before.

In Performance:

- **Record starts the profiler, and stops it.** It goes on while the window is closed or the editor is hidden.
- **Above the blocks is the frame's budget,** when the game [declared](15-profiler.md#budgets) one: the share of it that the budgets in `Frame` give out, and what's left or over.
- **Each block that the game or DNA times** is under the block it's in. Its numbers are averages over the frames it ran in, of the last 30. It has its milliseconds a frame, how many of the 30 frames it ran in, the longest it took in one frame, the cores a parallel system kept busy, its share of the frame, its [budget](15-profiler.md#budgets) as a share and in milliseconds, and under over, in how many frames it took longer.
- **A block's allocations and bytes** are the memory that it [asked for](15-profiler.md#what-it-timed) in a frame, and they're empty when it asked for none.
- **Above the blocks is how many threads run batches,** which is the most cores a parallel system can keep busy.
- **Under Jobs,** each [parallel system](12-entities.md#systems) has the milliseconds its batches took in a frame, added up over the threads that ran them.
- **Under Workers,** each thread has the milliseconds of the batches it ran.
- **A game built [without the profiler](15-profiler.md#leaving-it-out)** has no Performance window, and its item is dimmed.

## The Assistant

The Assistant, in the Window menu, is a chat with Claude, Anthropic's AI model. It's a [plugin](14-plugins.md#loading-them), which a game adds:

```xml
<Plugin Include="../../production/plugins/Dna.Editor.Assistant/Dna.Editor.Assistant.csproj" Host="bottlenoselabs.Dna.Editor" />
```

It needs [Claude Code's `claude` command](https://code.claude.com/docs/en/setup), which its VS Code extension doesn't add, and an API key from the [Claude Console](https://platform.claude.com). Set the key in a terminal, as `ANTHROPIC_API_KEY`, and start the game from there. Each question is billed to the key.

- **Claude knows only what you type.** It can't see the game, read files or run anything.
- **What you type goes to Anthropic,** and each chat is kept in Claude Code's folder on your computer.
- **A replay asks nothing,** so it isn't billed again.
