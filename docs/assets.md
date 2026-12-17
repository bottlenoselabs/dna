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
- **`Assets/Cooked/<GPU API>`** has what Assetyard makes from them, a folder for each [graphics API](gpu.md#where-it-runs), since a game is built for one. Each file keeps its path, and a `.slang` file becomes a `.shader`.
- **Shaders** are compiled by `slangc` for the graphics API: Metal Shading Language for Metal, and SPIR-V for Vulkan. For `None`, a shader is an empty file, and `slangc` isn't needed. See [Shaders](gpu.md#shaders).
- **Other files** are copied as they are, for now. Fonts, pictures and models will be cooked later.
- **Only what changed is cooked.** A file whose raw file is newer than its cooked one is cooked again, and a cooked file whose raw file is gone is removed.
- **A file that doesn't cook** is an error with its file, and line and column if there are any, and its cooked file stays the one from before.

## When it cooks

Every game and test project that has an `Assets/Raw` folder cooks its assets when it's built, for the build's `GpuApi`, so a game that's built always has its latest assets. The build copies them next to the game's executable, where the game [opens them by their path](files.md), such as `Shaders/Cube.shader`. Later, a published game will have its assets in its executable.

You can also run Assetyard yourself, from `src/cs/tools/Assetyard`:

```shell
dotnet run --project src/cs/tools/Assetyard -- cook src/cs/examples/Cubes --gpu-api Vulkan
```

- **`cook [<folder>]`** cooks every `Assets/Raw` in the folder and the folders in it, or in the working directory.
- **`--gpu-api Metal|Vulkan|None`** is the graphics API to cook for, with the same default as the build: Metal on macOS, Vulkan on Windows, and None elsewhere.
- **`--slangc <path>`** is the Slang compiler, `slangc` on the `PATH` if left out. The build passes `-p:SlangCompiler=` on to it.
- It exits with 0 when everything cooked, 1 when something didn't, and 2 when its command line is wrong.

Later, Assetyard will watch the raw files while a game runs, and the game will reload what it cooks.
