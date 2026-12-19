# Plugins

A plugin is a part that a game can go without, in a project of its own, such as the [in-game editor](13-in-game-editor.md). It's written as a game is: it uses only what a game can of DNA Framework, under the same [compiler rules](../03-working-on-dna/03-compiler-rules.md).

## Loading one

A game names the plugin's project in its project file:

```xml
<ItemGroup>
  <Plugin Include="../../production/plugins/Dna.Editor/Dna.Editor.csproj" />
</ItemGroup>
```

It loads the plugin by its type, once, when it starts:

```csharp
var editorResult = Plugin.Load<EditorPlugin>();
if (editorResult.IsError)
{
    Log.Error("The in-game editor couldn't start: {0}"u8, editorResult.Error);
    return 1;
}

var editor = editorResult.Value;
```

| Function | What it does |
|---|---|
| `HandleEvent(inputEvent)` | Gives the plugin an [input](02-input.md) event, and returns `true` when the plugin used it |
| `BeginWindow(ref clock, options)` | Shows the plugin's [Ui](10-ui.md) window where the game's `UiWindowOptions` say, with the game's [clock](03-time.md) to show and change. Returns `true` when the window is open, and then the game's own widgets go in it too, up to `EndWindow` |
| `EndWindow()` | Ends the window, only after a `BeginWindow` that returned `true` |
| `Destroy()` | Shuts the plugin down |

A `default` plugin isn't alive, and its functions do nothing.

## Compiled in, or a library

The game's code is the same for both:

- **With .NET,** the plugin is compiled into the game, and `Plugin.Load` only initializes it.
- **With Zero C#,** which every published game is built with, the plugin is a library of its own. The game's build makes it and copies it to `Plugins/` next to the executable: `Plugins/bottlenoselabs.Dna.Editor.dylib` on macOS, `.so` on Linux and `.dll` on Windows. `Plugin.Load` loads it from there, and gives an error when it's missing. The executable has none of the plugin's code.

## Writing one

A plugin's project references DNA Framework. It has one struct with `IPlugin`'s functions, and the function that its library exports:

```csharp
public partial struct EditorPlugin : IPlugin
{
    public static ReadOnlySpan<byte> LibraryName => "bottlenoselabs.Dna.Editor"u8;

    [UnmanagedCallersOnly(EntryPoint = Plugin.EntryPoint)]
    public static void Load(PluginLoad load)
    {
        load.Attach<EditorPlugin>();
    }

    public static Result Initialize()

    public static void Shutdown()

    public static bool HandleEvent(in InputEvent inputEvent)

    public static bool BeginWindow(ref GameClock clock, in UiWindowOptions options)

    public static void EndWindow()
}
```

`LibraryName` is the project's assembly name, which is the library's file name without its extension. `Attach` gives the library the game's memory, and initializes the plugin. It gives the game an error instead when the library was built with another DNA Framework than the game's.

## What a library shares with the game

A plugin's library has its own copy of DNA Framework's code, which works on the game's state:

- **Memory:** `Memory.Allocator` and the budgets are the game's, so what a plugin allocates counts as the game's.
- **Ui:** a plugin's windows and widgets are drawn with the game's.
- **Entities:** a plugin sees every [world](12-entities.md) that's alive, and what's in it.
- **Profiler:** a plugin starts and stops the game's [profiler](15-profiler.md), and reads what it timed.

The rest is the game's alone today. `Game`, `Input`, `Jobs` and the GPU aren't initialized in a library, so a plugin gets its input from `HandleEvent` and draws with the `Ui`. A plugin can't have components of its own yet either, because each copy of DNA Framework numbers its components.

A library stays loaded until the game ends.
