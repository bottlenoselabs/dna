# Logging

`Log` writes messages to the terminal, and to [a file](#where-the-log-goes):

```csharp
Log.Info("{0} joined, {1} players"u8, name, count);
```

```text
19:24:05.478 info: Ada joined, 3 players
```

Text is UTF-8. A message can have up to 6 values, each with a format, such as `{0:F2}`. A message without values is written as it is, so it can have braces. A message that's longer than 4,096 bytes is cut, and ends with "…".

## Values and formats

A value can be:

- a number, a `bool` or a `char`
- a `DateTime` or a `TimeSpan`
- UTF-8 text, such as `"Ada"u8`, or a `StringBounded`, `StringDynamic` or `StringInline`
- a DNA type that writes itself, such as an `Error` or a `MemoryCallSite`

`StringBounded.Append`, `AppendFormat` and `Error.Create` take the same values and formats.

| Format | Writes | Example |
| --- | --- | --- |
| `F2` | A number with that many decimals | 3.14159 → 3.14 |
| `0.00`, `00`, `0.##` | A digit for each `0`, and a decimal for each `#` unless it's a 0 at the end | 7 with `00` → 07 |
| `D4` | A whole number with at least that many digits | 42 → 0042 |
| `X`, `X8`, `x` | A whole number in hexadecimal | 255 → FF |
| `HH:mm:ss.fff` | A time: `yyyy`, `yy`, `MM`, `dd`, `HH`, `hh`, `mm`, `ss`, and `f` to `fffffff` for parts of a second | 19:24:05.478 |

Without a format, a `float` is written with up to 7 significant digits and a `double` with up to 15. A `DateTime` is written as 2026-12-05 19:24:05, and a `TimeSpan` as 1.02:03:04. A format that DNA doesn't know fails a [check](#checks).

A game's own struct can be a value too. It writes itself, and converts to a `StringFormatValue`:

```csharp
internal readonly struct Score(int points) : IStringFormattable
{
    public int Points { get; } = points;

    public static implicit operator StringFormatValue(in Score value)
    {
        return StringFormatValue.From(in value);
    }

    public int Write(
        Span<byte> destination,
        ReadOnlySpan<byte> format,
        out bool isWhole)
    {
        return StringFormatValue.FromInt32(Points).Write(destination, format, out isWhole);
    }
}
```

## Levels

| Method | For |
| --- | --- |
| `Log.Debug` | What helps while making the game |
| `Log.Info` | What the game did |
| `Log.Warning` | What's wrong, but the game can go on |
| `Log.Error` | What failed |

`MinimumLogLevel` in the project file is the lowest level that's built into the game: `Debug`, `Info`, `Warning`, `Error` or `None`. It's `Debug` by default, and `Info` in Release builds:

```xml
<MinimumLogLevel>Warning</MinimumLogLevel>
```

Calls below it are left out of the build, with the code that works out their values. So don't do anything in a value that the game needs, such as `Log.Debug("{0}"u8, enemies.Remove(enemy))`.

`Log.MinimumLevel` hides levels while the game runs. It also applies to DNA's own messages, which `MinimumLogLevel` doesn't leave out. It never hides a failed check.

## Checks

When a game uses something in a wrong way, such as a collection after `Destroy()`, a check fails:

- It writes why, and ends the game.
- The list of calls under it shows where the mistake is, unless the game [asks the player](01-game.md#when-the-game-stops-because-of-a-problem) what to do.
- With a debugger attached, the game stops at the check first, so you can look around.

What can fail for reasons a game should handle, such as a missing file or a shader that doesn't compile, doesn't fail a check. It gives back a result with an error, and the game decides what to do.

Release builds keep the checks too. To leave them out, set this in the project file:

```xml
<IsEnabledChecks>false</IsEnabledChecks>
```

## Reading the log

The last lines, up to `Log.MaximumEntryCount`, are kept in memory, and the in-game editor's [Diagnostics](13-in-game-editor.md#windows) shows them. Each has a number, one more than the line before:

```csharp
Span<byte> message = stackalloc byte[Log.MaximumMessageBytes];
for (var number = Log.FirstEntryNumber; number <= Log.LastEntryNumber; number++)
{
    if (Log.TryGetEntry(number, message, out var entry))
    {
        Show(entry.Level, message[..entry.MessageBytes]);
    }
}
```

- **`entry.CallSite`** is the file and line that logged it. It isn't known when the game is built without [checks](#checks).
- **The same line logged again** from the same place right after is one entry, and its `Count` goes up.
- **`TryGetEntry` returns `false`** when newer lines have pushed the line out.
- **`Log.GetCount(level)`** is how many messages of a level were logged, with those pushed out.
- **`Log.Clear`** forgets the lines and the counts.

## Where the log goes

The log goes to the terminal that started the game, on standard error.

Each time a game with a window starts, its log also gets a file, in `logs` in the [player's folder](06-files.md#the-players-folder), such as `logs/2026-12-26/17-20-19-688_0.1.0+2026.12.25.3956c782.txt`:

- **A failed check is at its end,** so a player can send the file to say why the game stopped. A published game's log also has the addresses of the calls, which [a script names](../03-working-on-dna/04-build-and-ci.md#naming-the-calls-in-a-players-log).
- **Each day has a folder,** and a file's name has when the game started and its version, if `GameOptions.Version` [says it](01-game.md#its-version).
- **DNA doesn't delete old ones,** but a player can. A file stops at 10 MB.
- **A browser has none:** the log is in its console.

Without a window, send the log to a file when you start the game:

```bash
./MyGame --no-window 2> log.txt
```
