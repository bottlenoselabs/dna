# In-game editor

DNA Editor's `EditorPlugin` is a window over the game for the people making it, not its players. It shows how the game is doing while it runs and lets them change it: pause it, step it once, make it slower or faster, see where its frames' time goes, and look at its memory and its worlds. F1 shows or hides it.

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

Between `BeginWindow` and `EndWindow`, a game adds its own sections under the editor's, with Ui widgets, such as checkboxes for its settings or buttons for cheats that skip ahead while it's tested:

```csharp
if (editor.BeginWindow(ref clock, options))
{
    if (Ui.CollapsingHeader("Cheats"u8))
    {
        Ui.Indent();
        if (Ui.Button("Give 100 gold"u8))
        {
            gold += 100;
        }

        Ui.Unindent();
    }

    editor.EndWindow();
}
```

## Sections

Each section is a collapsing header with the section under it. The [keyboard](10-ui.md#keyboard) opens them too: Tab goes to a header, and Enter or Right opens it.

| Section | What it shows |
|---|---|
| Time | The [clock](03-time.md) that the game gives `BeginWindow`, as a [form](10-ui.md#forms): its steps and game time. Paused pauses it, Step pauses it and adds one step, and Speed is a [dropdown](10-ui.md#dropdowns) of its speeds, from 1/16 to 256 times real time, each twice the one before. Frames go on while it's paused, so the camera and the Ui still move |
| Performance | Where a frame's time goes, from the [profiler](15-profiler.md). Start starts it and Stop stops it, and it goes on while the section is closed or the editor is hidden. What it timed stays until it's started again, and beside the button is how many frames that is. First the last 240 frames: their average time, how many of them that is a second, the slowest, and a plot with a column for each frame, the newest at the right. Its label says what the plot goes up to: the next of 1, 2, 5, 10, 20, 50 ms and so on above the slowest frame, so that it changes only when a frame is slower than that, or when the slowest has gone. Then each block of code that the game or DNA times, under the block it's in, with its milliseconds a frame, the same without the blocks in it, under self, how many times it ran a frame, the longest it took in one frame, its [goal](15-profiler.md#goals) if the game gave it one, and under over, in how many of the frames it took longer than that. Under Jobs, each [job](11-jobs.md) by its type's name, with the milliseconds its batches took in a frame, added up over the threads that ran them, how many batches that was, how many times it finished, the longest its batches took in one frame, and its goal and the frames over it, as a block has. Under Workers, the game's thread and each of the jobs' workers, with the milliseconds of the batches it ran in a frame, and how many. A game built [without the profiler](15-profiler.md#leaving-it-out) has no Performance section |
| Entities | Every [world](12-entities.md#inspecting) that's alive, in the order they were made, each under its own header with its systems, singletons, tables and entities |
| Memory | How much of the [memory](01-game.md) the game uses, each budget's use, limit and peak, and how many times it went over, and under Allocators, each allocator's use, peak and how many blocks it's lending. A count of blocks that only grows is a leak |

planetOS opens the editor with F1.
