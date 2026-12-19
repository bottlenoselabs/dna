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
- **`Assets/Cooked/<GPU API>`** has what Assetyard makes from them, a folder for each [graphics API](08-gpu.md#where-it-runs), since a game is built for one. Each file keeps its path, a `.slang` file becomes a `.shader`, and a `.font.json` file becomes a `.font`.
- **Shaders** are compiled by `slangc` for the graphics API: Metal Shading Language for Metal, and SPIR-V for Vulkan. For `None`, a shader is an empty file, and `slangc` isn't needed. See [Shaders](08-gpu.md#shaders).
- **Bitmap fonts** are JSON, with 12 rows of up to 7 pixels for each character, as [monogram](https://gitlab.com/datagoblin/monogram)'s are. Each row is a number, with its leftmost pixel in the lowest bit.
- **DNA's own shaders and font,** such as the [Ui](10-ui.md)'s, are cooked into every `Assets/Cooked/<GPU API>`, under `Dna/`, so a game has them without doing anything.
- **Other files** are copied as they are, for now. Pictures and models will be cooked later.
- **Only what changed is cooked.** A file whose raw file is newer than its cooked one is cooked again, and a cooked file whose raw file is gone is removed.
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
