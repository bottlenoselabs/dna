# Plugins

A plugin is a part that a game can go without, in a project of its own, such as the [in-game editor](13-in-game-editor.md). It's written as a game is: it uses only what a game can of DNA Framework, under the same [compiler rules](../03-working-on-dna/03-compiler-rules.md).

## Loading them

A game's project file lists its plugins:

```xml
<ItemGroup>
  <Plugin Include="../../production/plugins/Dna.Editor/Dna.Editor.csproj" />
  <Plugin Include="../ArenaOS.Editor/ArenaOS.Editor.csproj" Host="bottlenoselabs.Dna.Editor" />
</ItemGroup>
```

The game starts the ones in its list, in that order, without naming them in its code. One with a `Host` is started by that plugin instead: see [a plugin's own plugins](#a-plugins-own-plugins).

```csharp
var loaded = PluginList.Load();
if (!loaded.TryGetValue(out var plugins))
{
    Log.Error("A plugin couldn't start: {0}"u8, loaded.Error);
    return 1;
}
```

| Function | What it does |
|---|---|
| `HandleEvent(inputEvent)` | Gives the plugins an [input](02-input.md) event, and returns `true` when one used it |
| `HasInput` | `true` while a plugin has the input, such as the in-game editor while [editing](13-in-game-editor.md#playing-and-editing) |
| `Update(ref clock)` | Lets the plugins change the game's [clock](03-time.md). Call it on every frame, even one without an image, before the clock's `Advance` |
| `Show(ref clock)` | Shows the plugins' [Ui](10-ui.md), with the game's [clock](03-time.md) to show and change. Returns the [part of the screen](13-in-game-editor.md#the-games-part-of-the-screen) that's left for the game |
| `Destroy()` | Shuts the plugins down |

The list is empty in two games, and then its functions do nothing, and `Show` returns the whole screen:

- **A published game,** which leaves its plugins out. To publish one, add `IsPublished="true"` to its `Plugin` in the project file.
- **A game in a browser,** which has no plugins.

The game's code is the same with .NET and Zero C#. Only a game built with Zero C# can [swap a plugin](#changing-one-while-the-game-runs) while it runs.

## Changing one while the game runs

A game built with Zero C# swaps a plugin for its new build. With the [in-game editor](13-in-game-editor.md#hot-reload), it builds its libraries itself, each time you save the code of the game, its engine or its plugins, while Hot Reload is on.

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

A plugin's project imports `src/cs/build/Plugin/Sdk.props` and `Sdk.targets`, as a game's imports those in `build/Game`. It has one struct with `IPlugin`'s functions, and the function that its library exports:

```csharp
public partial struct EditorPlugin : IPlugin
{
    public static PluginStateType StateType => PluginStateType.Create<EditorState>();

    private static ref EditorState State => ref Plugin.GetState<EditorState>();

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<EditorPlugin>();
    }

    public static Result Initialize()

    public static void Shutdown()

    public static bool HandleEvent(in InputEvent inputEvent, bool isUsed)

    public static void Update(ref GameClock clock)

    public static GpuViewport Show(Plugin plugin, Plugin host, ref GameClock clock)

    public static bool BeginWindow(StringSpan title)

    public static void EndWindow()

    public static bool Command(StringSpan name, StringSpan parameters, out PluginArguments arguments)

    public static void CommandReply(StringSpan utf8)

    public static void CommandError(StringSpan utf8)
}
```

- `StateType` is the struct with all of the plugin's state, which a new build [takes over](#changing-one-while-the-game-runs). `Plugin.GetState` gives it. Don't keep state in static fields: each build has its own. A plugin without state returns `default`.

  ```csharp
  internal partial struct EditorState : IPluginState
  {
      public bool IsShown;
  }
  ```

- `HandleEvent` gets every event. `isUsed` says that the Ui or a plugin before it used this one.
- `Show` gets the plugin itself, and its `host`: the plugin that started it, or a `default` one when the game did. It returns `Ui.FreeArea`, which is what the [bars and docks](10-ui.md#docks) leave of the screen, in its pixels.
- `Attach` initializes the plugin, or gives it the state of the build before it. It gives the game an error instead when the library was built with another DNA Framework than the game's.

## A game's own plugin

A plugin can use a game's code, such as its components, to add tools for that game to the in-game editor. The game never references it. Its project names the game:

```xml
<ItemGroup>
  <Game Include="../ArenaOS/Games.ArenaOS.csproj" />
</ItemGroup>
```

The plugin uses only the game's `public` types. It finds the game's world with `WorldList.Read`, as [arenaOS](../03-working-on-dna/06-arenaos.md)'s does.

## A plugin's own plugins

A plugin starts plugins of its own with `PluginList.Load`, given its project's assembly name, which loads those that have that name as their `Host`. It passes on what it gets:

```csharp
State.Plugins.HandleEvent(inputEvent, isUsed);

State.Plugins.Update(ref clock);

State.Plugins.Show(plugin, ref clock);
```

## What a library shares with the game

- **Memory:** `Memory.Allocator` and the budgets are the game's, so what a plugin allocates counts as the game's.
- **Ui:** a plugin's windows and widgets are drawn with the game's.
- **Entities:** a plugin sees every [world](12-entities.md) that's alive, and what's in it. It can have components of its own, but the in-game editor doesn't show their names or fields.
- **Profiler:** a plugin starts and stops the game's [profiler](15-profiler.md), and reads what it timed.
- **Log:** a plugin's messages and the game's are kept together, and a plugin can [read them](07-logging.md#reading-the-log).
- **Textures:** a plugin reads a texture's size, but only the game makes one, destroys it or reads its pixels.
- **How the game runs:** `App.HasWindow` and `App.IsRecordingOrReplaying` are the game's.

`Input`, the GPU, a published game's assets and the rest of `App` aren't initialized in a library, so a plugin gets its input from `HandleEvent` and draws with the `Ui`.
