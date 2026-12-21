# In-game editor

DNA Editor's `EditorPlugin` is a window over the game for the people making it, not its players. It shows how the game is doing while it runs and lets them change it. F1 shows or hides it.

## Showing it

The in-game editor is a [plugin](14-plugins.md). A game names DNA Editor's project as a plugin in its project file:

```xml
<ItemGroup>
  <Using Include="bottlenoselabs.Dna.Editor" />
  <Plugin Include="../../production/plugins/Dna.Editor/Dna.Editor.csproj" />
</ItemGroup>
```

Then it loads the editor, passes it the input, shows its window with its other [Ui](10-ui.md) windows, and destroys it:

```csharp
var editorResult = Plugin.Load<EditorPlugin>();
var editor = editorResult.Value;

if (editor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent))
{
    continue;
}

if (editor.BeginWindow(ref clock, options))
{
    editor.EndWindow();
}

editor.Destroy();
```

`BeginWindow` returns `false` while the editor is hidden or its window is collapsed, and then there's no `EndWindow`. The game chooses where the window opens with `UiWindowOptions`.

## The game's own sections

Between `BeginWindow` and `EndWindow`, a game adds its own sections under the editor's, with Ui widgets, such as checkboxes for its settings or buttons for cheats:

```csharp
if (editor.BeginWindow(ref clock, options))
{
    var cheatsOptions = new UiPanelOptions
    {
        IsCollapsible = true,
        IsPadded = true
    };
    if (Ui.BeginPanel("CHEATS"u8, cheatsOptions))
    {
        if (Ui.Button("Give 100 gold"u8))
        {
            gold += 100;
        }

        Ui.EndPanel();
    }

    editor.EndWindow();
}
```

## Shapes in the world

`DebugDraw` draws lines and triangles in the world, over the game's picture and under its windows, to show what players don't see, such as [collision](16-engine-2d.md#seeing-collision). A game initializes it, as it does the [Ui](10-ui.md), adds shapes, and draws them before the Ui:

```csharp
DebugDraw.Initialize(GpuFormat.Bgra8Srgb);

DebugDraw.AddLine(start, end, color);
DebugDraw.AddTriangle(first, second, third, color);

renderer.Draw(commands, world, camera);
DebugDraw.Draw(commands, camera.GetWorldToClip(), pictureSize);
Ui.Draw(commands);
```

- **Positions are in the world.** `Draw` takes the matrix from the world to the picture, such as a [`Camera`](16-engine-2d.md#the-camera)'s, and the picture's size in pixels.
- **A line is as thick however near the camera is,** and lines are drawn over triangles.
- **Colors are in sRGB,** and a color's alpha is how much of it covers what's under it.
- **`Draw` draws what was added since the last `Draw`,** then forgets it. So a game adds shapes in the frame that draws them.
- **A frame has up to 16,384 lines and 8,192 triangles.** The rest are left out, and the log warns once. `DebugDrawOptions` gives `DebugDraw.Initialize` more, as `UiOptions` does for the Ui.

## The menu bar

While the editor is shown, its [menu bar](10-ui.md#menus) is across the top of the screen, and the game's windows stay under it.

- **View** shows or hides each section. Hide Editor hides the editor, as F1 does.
- **Playback** does what Time's buttons do: it pauses and resumes the clock, steps forward, and makes it faster, slower or back to normal speed. It also starts and stops the profiler.
- **Object**'s Destroy Entity… destroys the selected entity, after a [dialog](10-ui.md#dialogs) asks.
- **File, Edit and Help** have commands still to come, dimmed.

## Sections

Each section is a panel, closed at first, that its header opens.

| Section | What it shows |
|---|---|
| Time | The [clock](03-time.md) that the game gives `BeginWindow`: its steps and game time. Pause pauses it, Step Forward pauses it and adds one step, and Speed makes it slower or faster, from 1/16 to 256 times real time. Frames go on while it's paused, so the camera and the Ui still move |
| Performance | Where a frame's time goes, from the [profiler](15-profiler.md): the last frames' times, against the frame's budget, then its blocks, jobs and workers. Its Filters button shows only the blocks that went over their budget, or hides the blocks and jobs that took under 0.01 ms. Its header counts the blocks that went over their budget |
| Entities | A tree of every [world](12-entities.md#inspecting) that's alive, with its systems, singletons, tables and entities, and how many of each. Each entity is a row, with how many components it has, and a right click selects it and opens its menu, with Destroy Entity…. A search box over a world's entities shows those whose number, such as `#7`, or a component's name has its text. Go to finds a system or a singleton by its name. A system or singleton that's selected shows its fields under the tree, and an entity each of its components, to [edit](12-entities.md#inspecting) |
| Memory | How much of the [memory](01-game.md#memory-budgets) the game uses: how much of it the budgets give out and what's left or over, the last frames' use against it, each budget's limit, use and what it has left, in bytes and as a share of the limit, and its peak, and a list of the allocators with each one's use. The allocator that's selected shows its budget, use, peak, capacity, how many blocks it's lending, and how many times it allocated, freed and reset. A count of blocks that only grows is a leak. Its header counts the budgets that are over |

In Performance:

- **Record starts the profiler, and stops it.** It goes on while the section is closed or the editor is hidden.
- **Above the blocks is the frame's budget,** when the game [declared](15-profiler.md#budgets) one: the share of it that the budgets in `Frame` give out, and what's left or over.
- **Each block that the game or DNA times** is under the block it's in. Its numbers are averages over the frames it ran in, of the last 30. It has its milliseconds a frame, how many of the 30 frames it ran in, the longest it took in one frame, the cores a parallel system kept busy, its share of the frame, its [budget](15-profiler.md#budgets) as a share and in milliseconds, and under over, in how many frames it took longer.
- **A block's allocations and bytes** are the memory that it [asked for](15-profiler.md#what-it-timed) in a frame, and they're empty when it asked for none.
- **Above the blocks is how many threads run batches,** which is the most cores a parallel system can keep busy.
- **Under Jobs,** each [parallel system](12-entities.md#systems) has the milliseconds its batches took in a frame, added up over the threads that ran them.
- **Under Workers,** each thread has the milliseconds of the batches it ran.
- **A game built [without the profiler](15-profiler.md#leaving-it-out)** has no Performance section.
