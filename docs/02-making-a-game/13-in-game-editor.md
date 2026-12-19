# In-game editor

DNA Editor's `InGameEditor` is a window over the game for the people making it, not its players. It shows how the game is doing while it runs and lets them change it: pause it, step it once, make it slower or faster, and look at its memory and its worlds. F1 shows or hides it.

## Showing it

A game references `src/cs/production/plugins/Dna.Editor/Dna.Editor.csproj`, initializes the editor, passes it the input, shows it with its other [Ui](10-ui.md) windows, and shuts it down:

```csharp
InGameEditor.Initialize();

if (InGameEditor.HandleEvent(inputEvent) || Ui.HandleEvent(inputEvent))
{
    continue;
}

if (InGameEditor.Begin(options))
{
    InGameEditor.ShowTime(ref clock);
    InGameEditor.ShowEntities();
    InGameEditor.ShowMemory();
    InGameEditor.End();
}

InGameEditor.Shutdown();
```

`Begin` returns `false` while the editor is hidden, and the game chooses where it opens with `UiWindowOptions`. Each `Show` method adds a section, a collapsing header with the section under it, so the game picks the sections it needs, in the order it wants.

## The game's own sections

Between `Begin` and `End`, a game adds its own sections with Ui widgets, such as checkboxes for its settings or buttons for cheats that skip ahead while it's tested:

```csharp
if (Ui.CollapsingHeader("Cheats"u8))
{
    Ui.Indent();
    if (Ui.Button("Give 100 gold"u8))
    {
        gold += 100;
    }

    Ui.Unindent();
}
```

## Sections

| Section | What it shows |
|---|---|
| `ShowTime(ref clock)` | The [clock](03-time.md)'s steps and game time. Paused pauses it, Step pauses it and adds one step, and Slower and Faster halve and double its speed, from 1/16 to 256 times real time. Frames go on while it's paused, so the camera and the Ui still move |
| `ShowEntities()` | Every [world](12-entities.md#inspecting) that's alive, in the order they were made, each under its own header with its systems, singletons, tables and entities |
| `ShowMemory()` | How much of the [memory](01-game.md) the game uses, each budget's use, limit and peak, and how many times it went over, and under Allocators, each allocator's use, peak and how many blocks it's lending. A count of blocks that only grows is a leak |

The Planet opens the editor with F1.
