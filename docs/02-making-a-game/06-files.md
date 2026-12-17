# Files and paths

`Files` opens and creates files: the game's own, by a path in [one form for every operating system](#one-form-for-every-path), and others by the operating system's own path, such as a [recording of the input](02-input.md#recording-and-replaying). [Assetyard](09-assets.md) cooks the game's assets into its folder.

## Reading and writing a file

```csharp
var writer = Files.Create(FileFolder.System, "scores.txt"u8);
var written = writer.Write("1200\n"u8);
writer.Close();
if (written.IsError)
{
    return;
}
```

- **Each call names the folder that the path starts in:**
  - `FileFolder.Game` is the [game's folder](#the-games-folder), with a path in [DNA's form](#one-form-for-every-path), such as `Levels/First.level`. A path that isn't in that form, such as `../secret.txt`, is `ErrorCode.NotParsed`.
  - `FileFolder.Assets` is where the game's [cooked assets](09-assets.md#when-it-cooks) are, with a path in DNA's form too, such as `Shaders/Triangle.shader`: the project's `Assets/Cooked/<GPU API>` folder in a game that's built, and the game's folder in a published one.
  - `FileFolder.System` takes the operating system's own path, relative to the working directory, such as one from the game's command line.
  - Later, there will be others, such as a folder for the player's saves.
- **Creating and opening:** `Files.Create` makes a file, or empties the one that's there, and gives a `FileWriter` to write to it. `Files.Open` gives a `FileReader` to read one. `Files` only opens and creates them: what's done with a file is done with its reader or writer.
- **Writing and reading:** a `FileWriter`'s `Write` adds bytes at the end of what's written. A `FileReader`'s `Read(destination, offset)` reads from anywhere in the file, and gives how many bytes it read: fewer than asked for at the end of the file. `GetSize` gives its size in bytes.
- **Whole files:** a `FileReader`'s `ReadAll(allocator, out block)` reads the whole file into a block from a memory allocator, which the game frees.
- **When a file can't be opened or created,** `Files.Open` or `Files.Create` logs an error that names it, and gives a reader or writer that isn't open, whose `IsOpen` is false. Everything done with it then returns that error, such as `ErrorCode.FileMissing`, without logging it again. So check the result where the file is used, as above, and not after opening it.
- **Closing:** close a reader or writer when it's done. Closing one that isn't open does nothing. When something else fails, the result has the error, or `Destroyed` for a reader or writer that was never opened, such as `default(FileReader)`.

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

A game started with `dotnet Game.dll` has `dotnet` as its executable. Then the game's folder is the folder of the first `.dll` on its command line. When that path is relative, it's relative to the working directory, so such a game mustn't change its working directory. `dotnet run` and a published game start the game's own executable, so this doesn't apply to them.

```csharp
var file = Files.Open(FileFolder.Game, "Textures/Grass.png"u8);
var read = file.ReadAll(Memory.Allocator, out var block);
file.Close();
if (read.IsError)
{
    return;
}

Memory.Allocator.Free(block);
```

DNA asks the operating system for the folder each time, and keeps nothing.

## Assets are named by their path

This is planned, and not there yet. An asset's name will be its path, kept as a hash, like a `StringName`. Upper and lower case will give the same hash, so `Textures/Grass.png` and `textures/grass.png` will be the same asset. That's what macOS and Windows do with file names, and Linux doesn't. So that a game works the same everywhere, cooking will stop when two files differ only in case.

An asset name may get a type of its own, such as `StringAssetName`, if it needs more than a `StringName` has.
