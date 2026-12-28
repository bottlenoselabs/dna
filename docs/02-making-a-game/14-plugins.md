# Plugins

A plugin is a part that a game can go without, in a project of its own, such as the [in-game editor](13-in-game-editor.md). It's written as a game is: it uses only what a game can of DNA Framework, under the same [compiler rules](../03-working-on-dna/03-compiler-rules.md).

## Loading one

A game names the plugin's project in its project file:

```xml
<ItemGroup>
  <Plugin Include="../../production/plugins/Dna.Editor/Dna.Editor.csproj" />
</ItemGroup>
```

A game that includes the plugin loads it by its name, once, when it starts. The game's code doesn't use the plugin's types:

```csharp
var editor = default(Plugin);
if (Plugin.IsIncluded("bottlenoselabs.Dna.Editor"u8))
{
    var editorResult = Plugin.Load("bottlenoselabs.Dna.Editor"u8);
    if (editorResult.IsError)
    {
        Log.Error("The in-game editor couldn't start: {0}"u8, editorResult.Error);
        return 1;
    }

    editor = editorResult.Value;
}
```

| Function | What it does |
|---|---|
| `HandleEvent(inputEvent)` | Gives the plugin an [input](02-input.md) event, and returns `true` when the plugin used it |
| `Show(ref clock)` | Shows the plugin's [Ui](10-ui.md), with the game's [clock](03-time.md) to show and change. Returns the [part of the screen](13-in-game-editor.md#the-games-part-of-the-screen) that's left for the game |
| `BeginWindow(title)` | Begins a window of the game's own that the plugin opens and closes. Returns `true` when it's shown, and then the game's widgets go in it, up to `EndWindow` |
| `EndWindow()` | Ends the window, only after a `BeginWindow` that returned `true` |
| `Command(name, parameters, out arguments)` | Adds a [command of the game's own](13-in-game-editor.md#the-games-own-commands), and returns `true` when it was typed |
| `CommandReply(text)`, `CommandError(text)` | Answers the command |
| `Destroy()` | Shuts the plugin down |

`Plugin.IsIncluded` is `false` in two games:

- **A published game,** which leaves its plugins out. To publish one, add `IsPublished="true"` to its `Plugin` in the project file.
- **A game in a browser,** which has no plugins.

A `default` plugin isn't alive, and its functions do nothing. `Show` returns the whole screen.

The game's code is the same with .NET and Zero C#:

- **With .NET,** the plugin is loaded from where its project builds it.
- **With Zero C#,** which every published game is built with, the plugin is a library of its own. The game's build copies it to `Plugins/`, next to the executable.

## Changing one while the game runs

A game built with Zero C# swaps a plugin for its new build. With the [in-game editor](13-in-game-editor.md#the-toolbar), it builds its libraries itself, each time you save the code of the game, its engine or its plugins, while Hot Reload is on.

For a game without the editor, start WatchCode in a terminal next to it, with the options that the game was built with:

```bash
dotnet run --project src/cs/production/tools/WatchCode -- src/cs/games/ArenaOS -c Release
```

To build them once, without watching:

```bash
dotnet build src/cs/games/ArenaOS -c Release -p:IsZeroCSharp=true -t:BuildPlugins
```

- **The plugin keeps its state,** so the in-game editor stays open as it was. It starts again when a field or a constant of its [state](#writing-one) changed.
- **After a change to what `Initialize` does,** start the game again, because a plugin that keeps its state isn't initialized again.
- **After a change to a component's fields,** close the game and build it again, because its worlds have the old ones.
- **After a change to DNA Framework,** close the game and build it again, because the plugin and the game have to be built with the same one. A game that's running refuses the new build and keeps the old one.

## Writing one

A plugin's project references DNA Framework. It has one struct with `IPlugin`'s functions, and the function that its library exports:

```csharp
public partial struct EditorPlugin : IPlugin
{
    public static ReadOnlySpan<byte> LibraryName => "bottlenoselabs.Dna.Editor"u8;

    public static PluginStateType StateType => PluginStateType.Create<EditorState>();

    private static ref EditorState State => ref Plugin.GetState<EditorState>();

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<EditorPlugin>();
    }

    public static Result Initialize()

    public static void Shutdown()

    public static bool HandleEvent(in InputEvent inputEvent)

    public static GpuViewport Show(ref GameClock clock)

    public static bool BeginWindow(ReadOnlySpan<byte> title)

    public static void EndWindow()

    public static bool Command(ReadOnlySpan<byte> name, ReadOnlySpan<byte> parameters, out PluginArguments arguments)

    public static void CommandReply(ReadOnlySpan<byte> utf8)

    public static void CommandError(ReadOnlySpan<byte> utf8)
}
```

- `LibraryName` is the project's assembly name.
- `StateType` is the struct with all of the plugin's state, which a new build [takes over](#changing-one-while-the-game-runs). `Plugin.GetState` gives it. Don't keep state in static fields: each build has its own. A plugin without state returns `default`.

  ```csharp
  internal partial struct EditorState : IPluginState
  {
      public bool IsShown;
  }
  ```

- `Show` returns `Ui.FreeArea`, which is what the [bars and docks](10-ui.md#docks) leave of the screen, in its pixels.
- `Attach` initializes the plugin, or gives it the state of the build before it. It gives the game an error instead when the library was built with another DNA Framework than the game's.

## What a library shares with the game

- **Memory:** `Memory.Allocator` and the budgets are the game's, so what a plugin allocates counts as the game's.
- **Ui:** a plugin's windows and widgets are drawn with the game's.
- **Entities:** a plugin sees every [world](12-entities.md) that's alive, and what's in it. It can have components of its own, but the in-game editor doesn't show their names or fields.
- **Profiler:** a plugin starts and stops the game's [profiler](15-profiler.md), and reads what it timed.
- **Log:** a plugin's messages and the game's are kept together, and a plugin can [read them](07-logging.md#reading-the-log).
- **Textures:** a plugin reads a texture's size, but only the game makes one, destroys it or reads its pixels.
- **How the game runs:** `Game.HasWindow` and `Game.IsRecordingOrReplaying` are the game's.

`Input`, the GPU, a published game's assets and the rest of `Game` aren't initialized in a library, so a plugin gets its input from `HandleEvent` and draws with the `Ui`.
