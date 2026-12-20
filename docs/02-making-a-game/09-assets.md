# Assets

A game's assets are the files it loads, such as its shaders. Assetyard, DNA's asset pipeline, cooks them: from the files you edit to the files the game loads, in formats that suit the game and the computer it's built for.

## Raw and cooked

```text
Assets/
  Raw/                  What you edit, in the repository
    Shaders/Cube.slang
  Cooked/               What Assetyard makes, which git ignores
    Metal/
      Shaders/Cube.shader
    Vulkan/
      Shaders/Cube.shader
```

- **`Assets/Raw`,** in the game's project folder, has the files you edit.
- **`Assets/Cooked/<GPU API>`** has what Assetyard makes from them, a folder for each [graphics API](08-gpu.md#where-it-runs), since a game is built for one. Each file keeps its path, a `.slang` file becomes a `.shader`, a `.ttf` font with its `.font.json` settings becomes a `.font`, and a folder named `….icons` becomes one file with its name.
- **Shaders** are compiled by `slangc` for the graphics API: Metal Shading Language for Metal, and SPIR-V for Vulkan. For `None`, a shader is an empty file, and `slangc` isn't needed. See [Shaders](08-gpu.md#shaders).
- **Fonts** are TrueType files, `.ttf`, each with its settings beside it: a `.font.json` file with the same name, which lists the characters to cook, such as `{"characters": "ABC abc 123"}`. `Fonts/Game.ttf` and `Fonts/Game.font.json` cook into one file, `Fonts/Game.font`: a picture with a rectangle for each character, at 32 pixels for the font's size, and where each character is in it and on its line. As with icons, a pixel says how far it is from the character's ink, so text is drawn with a smooth edge at any size. A font has TrueType outlines, not the PostScript ones of an `.otf` file, and has every character that its settings list. Anything else is an error. For now, the [Ui](10-ui.md) draws only DNA's own fonts.
- **Icons** are the SVG files in a folder whose name ends with `.icons`, such as `Ui/Game.icons/`. They cook into one file, `Ui/Game.icons`: a picture with a square of 48 by 48 pixels for each icon, in the order of the files' names, after an empty first square. A pixel says how far it is from the icon's ink, so the icon is drawn with a smooth edge at any size. An icon is 16 by 16, with a `viewBox` of `0 0 16 16`, and made of `<path>` elements with lines, arcs and cubic curves, each filled, or stroked with round caps and joins. Anything else is an error. For now, the [Ui](10-ui.md) draws only DNA's own icons.
- **DNA's own shaders, fonts and icons,** such as the [Ui](10-ui.md)'s, are cooked into every `Assets/Cooked/<GPU API>`, under `Dna/`, so a game has them without doing anything. [DNA Engine 2D](16-engine-2d.md)'s shaders are there too, under `Dna/Engine2D/`, in a game that uses it or not.
- **Other files** are copied as they are, for now. Pictures and models will be cooked later.
- **Only what changed is cooked.** A file whose raw file is newer than its cooked one is cooked again, a font when either of its two files is, and a cooked file whose raw file is gone is removed.
- **A file that doesn't cook** is an error with its file, and line and column if there are any, and its cooked file stays the one from before.

## When it cooks

Assetyard cooks when you run it, and when a game is published. Building a game doesn't cook its assets: later, DNA Engine's editor will run Assetyard for you while you work. Until then, run it yourself, from the repository's folder:

```shell
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/examples/Cubes
```

The game [opens its assets by their path](06-files.md) in `FileFolder.Assets`, such as `Shaders/Cube.shader`:

- **A game that's built,** with `dotnet build` or `dotnet run`, reads them from its project's `Assets/Cooked/<GPU API>` folder. The build writes that folder's full path to `CookedAssets.txt`, next to the game's executable. Nothing is copied, so the game sees what Assetyard cooks while it runs. A shader that isn't cooked is an error that says how to cook it.
- **A published game,** from `dotnet publish`, which builds it with Zero C#, cooks its assets for the build's `GpuApi` first, and has them next to its executable, without `CookedAssets.txt`. Later, it will have them in its executable.
- **Tests** that read assets, such as DNA Framework's, need them cooked before `dotnet test`. CI cooks everything in `src/cs` before it builds.

- **`cook [<folder>]`** cooks every `Assets/Raw` in the folder and the folders in it, or in the working directory.
- **`--gpu-api Metal|Vulkan|None`** is the graphics API to cook for, with the same default as the build: Metal on macOS, Vulkan on Windows, and None elsewhere. Cook for the `GpuApi` you build with, such as `--gpu-api Vulkan` for `-p:GpuApi=Vulkan`.
- **`--slangc <path>`** is the Slang compiler, `slangc` on the `PATH` if left out. Publishing passes `-p:SlangCompiler=` on to it.
- It exits with 0 when everything cooked, 1 when something didn't, and 2 when its command line is wrong.

## Watching while a game runs

`watch` cooks what changed, and then again each time a raw file changes, until you press Ctrl+C. Run it in a terminal next to the game:

```shell
dotnet run --project src/cs/production/tools/Assetyard -- watch src/cs/examples/Cubes
dotnet run --project src/cs/examples/Cubes
```

- **It waits for the operating system** to say that a file in `Assets/Raw` changed, so it does nothing in between. It cooks a moment after the last change, so that saving several files cooks once.
- **A game that's built reloads its shaders.** Each time Assetyard cooks, it writes the time to `Assets/Cooked/<GPU API>/.cooked`. Once the game has made a pipeline from a shader file, a thread of its own waits for the operating system to say that this folder changed: with kqueue on macOS, inotify on Linux and `FindFirstChangeNotificationW` on Windows. It does nothing until then. `Game.BeginFrame` only looks at what the thread found, and when the folder changed, the game reads the shaders of its pipelines again. Each pipeline whose shader is different is made again, under the same `GpuRenderPipeline` or `GpuComputePipeline`, so the game's code doesn't change. The log says which shaders were reloaded.
- **A shader that doesn't compile** stays as it was in the game, and the log says why. Assetyard's message has its line and column.
- **A published game** has no `CookedAssets.txt`, so it doesn't look for changes.
- **Only shaders are reloaded** for now, and only those of pipelines made from `GpuShader.ReadFromFile`. Changes to `Dna.slang` need Assetyard to be built again, by `dotnet run`.
