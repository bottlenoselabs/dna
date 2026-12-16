# Files and paths

DNA doesn't read files yet: shaders and fonts are in the code. This page is how it will name files when it does, with the asset pipeline. It's decided now so that everything that names a file follows it from the start.

## One form for every path

A path in DNA looks the same on every operating system:

```text
textures/planet/grass.png
```

- **UTF-8, with `/` between its parts,** never `\`, on Windows too.
- **Relative to the game's folder.** There's no drive letter, such as `C:`, no network share, such as `\\server\share`, and no `/` at the start.
- **No `.` or `..`, and no `/` at the end.** A path can't reach outside the game's folder.
- **Known in advance.** DNA doesn't search folders for a file, so a missing file is found when the game is cooked, not while it's played.

DNA turns a path into the operating system's own form only where it calls the operating system: on Windows, `\` between its parts, UTF-16, and the `\\?\` form that allows long paths.

The memory's call sites already follow this: the leak report names each file relative to its project, such as `Gpu/GpuDevice.cs`, on every operating system.

## The game's folder

The game's folder is the folder of its executable, which DNA asks the operating system for: `_NSGetExecutablePath` on macOS, `/proc/self/exe` on Linux and `GetModuleFileNameW` on Windows. It's never the working directory: a game started from Finder, Explorer or Steam has another one, and on Windows each drive has its own.

## Assets are named by their path

An asset's name is its path, kept as a hash, like a `StringName`. Upper and lower case give the same hash, so `Textures/Grass.png` and `textures/grass.png` are the same asset. That's what macOS and Windows do with file names, and Linux doesn't. So that a game works the same everywhere, cooking stops when two files differ only in case.

An asset name may get a type of its own, such as `StringAssetName`, if it needs more than a `StringName` has.
