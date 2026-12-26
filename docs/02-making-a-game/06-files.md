# Files and paths

`Files` opens and creates files. The game's own and the player's have a path in [one form for every operating system](#one-form-for-every-path). Others have the operating system's own path, such as a [recording of the input](02-input.md#recording-and-replaying).

## Reading and writing a file

```csharp
var replaced = Files.Replace(FileFolder.PlayerData, "scores.txt"u8, "1200\n"u8);
if (replaced.IsError)
{
    Log.Warning("The scores couldn't be saved: {0}"u8, replaced.Error);
}
```

- **Each call names the folder that the path starts in:**
  - `FileFolder.Game` is the [game's folder](#the-games-folder), with a path in [DNA's form](#one-form-for-every-path), such as `Levels/First.level`. A path that isn't in that form, such as `../secret.txt`, is `ErrorCode.NotParsed`.
  - `FileFolder.Assets` is where the game's [cooked assets](09-assets.md#when-it-cooks) are, with a path in DNA's form too, such as `Shaders/Triangle.shader`. The letters A to Z are the same in upper and lower case, on every platform.
  - `FileFolder.RawAssets` is where the game's [raw assets](09-assets.md#raw-and-cooked) are, for a tool that edits them, such as the in-game editor. Its paths need each file's exact upper and lower case. Only a game that's built has them, which `Assets.HasRaw` tells: in a published one, a path in it is `ErrorCode.FileMissing`.
  - `FileFolder.PlayerData` is the [player's folder](#the-players-folder), for settings and saved games.
  - `FileFolder.System` takes the operating system's own path, relative to the working directory, such as one from the game's command line.
- **Creating and opening:** `Files.Create` makes a file, or empties the one that's there, and gives a `FileWriter` to write to it. `Files.Open` gives a `FileReader` to read one.
- **Replacing a file:** `Files.Replace(folder, path, bytes)` writes the whole file, and keeps the old one if that fails, such as on a full disk. Use it for what someone made.
- **Writing and reading:** a `FileWriter`'s `Write` adds bytes at the end of what's written. A `FileReader`'s `Read(destination, offset)` reads from anywhere in the file, and gives how many bytes it read: fewer than asked for at the end of the file. `GetSize` gives its size in bytes.
- **Whole files:** a `FileReader`'s `ReadAll(allocator, out block)` reads the whole file into a block from a memory allocator, which the game frees.
- **When a file can't be opened or created,** the [log](07-logging.md) names it, and the reader or writer isn't open: its `IsOpen` is false. Everything done with it returns the error, such as `ErrorCode.FileMissing`, so check the result where the file is used.
- **A file that may be missing:** `Files.Exists` says whether it's there, without the log's error.
- **Closing:** close a reader or writer when it's done. Closing one that isn't open does nothing.

## The player's folder

What belongs to a player goes in `FileFolder.PlayerData`, with a path in [DNA's form](#one-form-for-every-path), such as `saves/first.save`. Name its folders and files in lowercase, because `Saves` and `saves` are the same folder on some computers and two on others. The folder, and the ones in the path, are created when the game first writes to them. It's named after the game's [id](01-game.md#its-id):

| Platform | Folder |
| --- | --- |
| macOS | `~/Library/Application Support/<id>` |
| Windows | `%LOCALAPPDATA%\<id>` |
| Linux | `$XDG_DATA_HOME/<id>`, or `~/.local/share/<id>` |
| Browser | The site's local storage, which has little room, such as for settings and small saves |

A game that's recorded, replayed or [without a window](01-game.md#without-a-window) should play the same for everyone. So don't read the player's files then: ask `Game.IsRecordingOrReplaying` and `Game.HasWindow`.

## One form for every path

A path in DNA looks the same on every operating system:

```text
textures/planet/grass.png
```

- **UTF-8, with `/` between its parts,** never `\`, on Windows too.
- **Relative to the folder that the call names.** There's no drive letter, such as `C:`, no network share, such as `\\server\share`, and no `/` at the start.
- **No `.` or `..`, and no `/` at the end.** A path can't reach outside that folder.
- **Known in advance.** DNA doesn't search folders for a file.

## The game's folder

The game's folder is the folder of its executable, never the working directory: a game started from Finder, Explorer or Steam has another one.

A game started with `dotnet Game.dll` has `dotnet` as its executable. Then the game's folder is the folder of the first `.dll` on its command line, and the game mustn't change its working directory.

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
