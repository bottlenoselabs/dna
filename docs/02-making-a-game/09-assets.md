# Assets

A game's assets are the files it loads, such as its shaders. Assetyard, DNA's asset pipeline, cooks them: from the files you edit to the files the game loads.

## Raw and cooked

```text
assets/
  raw/                  What you edit, in the repository
    shaders/cube.slang
    sounds/shot.wav
  cooked/               What Assetyard makes, which git ignores
    shaders/metal/cube.shader
    shaders/vulkan/cube.shader
    sounds/shot.sound
```

- **`assets/raw`,** in the game's project folder, has the files you edit. Their folders and names are in lower case, because Linux tells `Grass.png` from `grass.png`: a capital letter from A to Z is an error, and that file isn't cooked.
- **`assets/cooked`** has what Assetyard makes from them. Each file keeps its path. Two files that cook into the same one, such as `grass.png` and `grass.texture`, are an error.
- **Shaders** are `.slang` files, and cook into `.shader` files, in a folder for each [graphics API](08-gpu.md#where-it-runs). A game leaves that folder out of the path. See [Shaders](08-gpu.md#shaders).
- **Images** are `.png` files, and cook into `.texture` files, which [`GpuTexture.ReadFromFile`](08-gpu.md#textures) reads. One that's interlaced, or has 16 bits for each part of a color, doesn't cook.
- **Sounds** are `.wav` files, or `.sound.json` files that describe a sound, and cook into `.sound` files. A `.wav` cooks only if it's mono or stereo, with 48,000 samples a second of 16 bits each. See [Sounds](17-sounds.md).
- **Music** is `.music.json` files, and cooks into `.music` files. See [Describing music](17-sounds.md#describing-music).
- **Fonts** are TrueType files, `.ttf`, each with a `.font.json` file of the same name beside it. It lists the characters to cook, such as `{"characters": "ABC abc 123"}`, and the font has every one of them. The two cook into one `.font` file.
- **Icons** are the SVG files in a folder whose name ends with `.icons`, such as `ui/game.icons/`. They cook into one file, `ui/game.icons`. An icon is 16 by 16, with a `viewBox` of `0 0 16 16`, and made of `<path>` elements, each filled, or stroked with round caps and joins.
- **Animation clips** are `.clip2d.json` files, and cook into `.clip2d` files. Each names a parts file beside it, a `.parts.json` file that lists the names of its tracks, so the first is track 0. A key has `seconds`, and an `angle` in degrees and an `offset`, which are 0 when left out:

  ```json
  { "parts": ["Body", "Leg"] }
  ```

  ```json
  {
    "parts": "character.parts.json",
    "durationSeconds": 0.5,
    "isLooping": true,
    "tracks": {
      "Leg": [
        { "seconds": 0, "angle": 34 },
        { "seconds": 0.25, "angle": -34, "offset": [0, 1] }
      ]
    }
  }
  ```

- **Maps** are `.map2d.json` files, and cook into `.map2d` files. Each names a tile set file beside it, a `.tiles.json` file. See [Maps](16-engine-2d.md#maps).
- **DNA's own shaders, fonts and icons** are cooked into every game's assets, under `Dna/`. The [Ui](10-ui.md) draws only DNA's own fonts and icons.
- **Origins** are `.origin.json` files, which say how [an asset was made with AI](18-studio.md#making-a-sound). They aren't cooked.
- **Other files** are copied as they are.
- **A file that doesn't cook** is an error with its file, line and column, and its cooked file stays the one from before.

## When it cooks

Assetyard cooks when you run it, and when a game is published. Building a game doesn't cook its assets. Run it from the repository's folder:

```shell
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/examples/Triangle
```

- **`cook [<folder>]`** cooks every `assets/raw` in the folder and the folders in it, or in the working directory.
- **`--gpu-api Metal|Vulkan|WebGpu|None`** is the graphics API to cook for, with the same default as the build's [`GpuApi`](08-gpu.md#where-it-runs). `None` doesn't need the Slang compiler.
- **`--slangc <path>`** is the Slang compiler, `slangc` on the `PATH` if left out. When you publish, give it with `-p:SlangCompiler=`.

## Opening an asset

What DNA loads, such as a texture or a sound, opens its own asset. A game opens any other with `Assets.Open`:

```csharp
var asset = Assets.Open("levels/first.txt"u8);
var read = asset.ReadAll(Memory.Allocator, out var block);
asset.Close();
if (read.IsError)
{
    return;
}

Memory.Allocator.Free(block);
```

- **It gives an `AssetReader`,** which is used as a [`FileReader`](06-files.md#reading-and-writing-a-file) is. `Assets.Exists` says whether an asset is there.
- **A path starts in the game's assets,** in [DNA's form](06-files.md#one-form-for-every-path). The letters A to Z are the same in upper and lower case, on every platform.
- **A tool that edits [raw assets](#raw-and-cooked),** such as the in-game editor, uses `Assets.OpenRaw` and `Assets.ReplaceRaw`. Only a game that's built has them, which `Assets.HasRaw` tells.

Where the assets are depends on how the game was made:

- **A game that's built,** with `dotnet build` or `dotnet run`, reads them from its project's `assets/cooked` folder. A shader that isn't cooked is an error that says how to cook it.
- **A published game,** from `dotnet publish`, cooks its assets first, and has them in [bundles](#bundles) next to its executable.

## Bundles

A bundle is a file with many assets, which a game loads and unloads at once, such as those of a level. A folder in `assets/raw` whose name ends with `.bundle` is one, and everything else is in the main bundle, which is always open:

```csharp
var bundle = Assets.LoadBundle("levels/cave.bundle"u8).Value;
var map = Map.ReadFromFile("levels/cave.bundle/cave.map2d"u8).Value;

bundle.Destroy();
```

- **An asset of a bundle opens only while its bundle is loaded,** in a game that's built too, so a missing `Load` shows before you publish.
- **Loading reads the whole bundle into memory,** and `Destroy` frees it. What the game made from its assets, such as a texture or a map, stays until the game destroys that.
- **At most `Assets.MaximumLoadedBundleCount`, 64,** are loaded at once. Loading another returns an error.

## Watching while a game runs

A game with the [in-game editor](13-in-game-editor.md#windows) does this itself: it starts Assetyard, which cooks what changed, and then again each time a raw file changes, until the game ends. Hot Reload, in the editor's [status bar](13-in-game-editor.md#hot-reload), turns it off and on. It's off without a window, and while [recording or replaying](02-input.md).

For a game without the editor, run `watch` in a terminal next to it, until you press Ctrl+C:

```shell
dotnet run --project src/cs/production/tools/Assetyard -- watch src/cs/examples/Triangle
dotnet run --project src/cs/examples/Triangle
```

- **A game that's built reloads its shaders, its images and its sounds** when they're cooked again, and the log says which. Its [animation clips](16-engine-2d.md#animation) are too, if it calls `Animation.ReloadClips`, and its [map](16-engine-2d.md#editing-a-map), if it calls `Maps.Reload`. A published game doesn't reload.
- **A shader that doesn't compile** stays as it was in the game, and the log says why.
- **An image that has a new size** needs the game to start again.
- **Of shaders, only those of pipelines** made from `GpuShader.ReadFromFile` are reloaded.
- **For other assets,** `Assets.CookedCount` goes up each time assets are cooked again, so a game knows when to read its own.
