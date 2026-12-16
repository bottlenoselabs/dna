# Files and paths

`File` reads and writes a file, such as a [recording of the input](input.md#recording-and-replaying). Shaders and fonts are still in the code. This page is how DNA will name the game's own files, with the asset pipeline. It's decided now so that everything that names a file follows it from the start.

## Reading and writing a file

```csharp
var created = File.Create("scores.txt"u8);
if (created.IsError)
{
    Log.Write(LogLevel.Error, "No scores: {0}"u8, created.Error);
    return;
}

var file = created.Value;
var written = file.Write("1200\n"u8);
file.Close();
if (written.IsError)
{
    Log.Write(LogLevel.Error, "No scores: {0}"u8, written.Error);
}
```

- `File.Create` makes a file, or empties the one that's there, to write to. `File.Open` opens one to read.
- `Write` adds bytes at the end of what's written. `Read(destination, offset)` reads from anywhere in the file, and gives how many bytes it read: fewer than asked for at the end of the file. `GetSize` gives its size in bytes.
- `File.Read(path, destination)` reads the start of a file, and `File.ReadAll(path, allocator, out block)` reads a whole file into a block from a memory allocator, which the game frees.
- Close a file when it's done. When something fails, the result has the error, such as `ErrorCode.FileMissing`, or `Destroyed` for a file that isn't open.
- For now, a path is the operating system's own, relative to the working directory. Paths in the form below, relative to the game's folder, come with the assets.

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
