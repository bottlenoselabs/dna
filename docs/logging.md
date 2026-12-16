# Logging

`Log` writes messages to the terminal:

```csharp
Log.Info("{0} joined, {1} players"u8, name, count);
```

```text
19:24:05.478 info: Ada joined, 3 players
```

Text is UTF-8, and logging makes no garbage. A message can have up to 6 values, each with a format, such as `{0:F2}`. A message without values is written as it is, so it can have braces. A message that's longer than 4096 bytes is cut, and ends with "…".

## Values and formats

A value can be a number, a `bool`, a `char`, a `DateTime`, a `TimeSpan`, UTF-8 text such as `"Ada"u8`, a `StringFixed`, `StringDynamic` or `StringName`, or a DNA type that writes itself, such as an `Error` or a `MemoryCallSite`. DNA writes them itself, so they come out the same on every platform. `StringFixed.Append`, `AppendFormat` and `Error.Create` take the same values and formats.

| Format | Writes | Example |
| --- | --- | --- |
| `F2` | A number with that many decimals | 3.14159 → 3.14 |
| `0.00`, `00`, `0.##` | A digit for each `0`, and a decimal for each `#` unless it's a 0 at the end | 7 with `00` → 07 |
| `D4` | A whole number with at least that many digits | 42 → 0042 |
| `X`, `X8`, `x` | A whole number in hexadecimal | 255 → FF |
| `HH:mm:ss.fff` | A time: `yyyy`, `yy`, `MM`, `dd`, `HH`, `hh`, `mm`, `ss`, and `f` to `fffffff` for parts of a second | 19:24:05.478 |

Without a format, a whole number is written in full, a `float` with up to 7 significant digits and a `double` with up to 15, such as 0.1 or 1E+20. A `DateTime` is written as 2026-12-05 19:24:05, and a `TimeSpan` as 1.02:03:04. A half is rounded away from zero, so 0.125 with `F2` is 0.13, and a number that's rounded to 0 has no minus sign. A format that DNA doesn't know fails a check.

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

Calls below it are left out of the build, with their text and the code that works out their values. So don't do anything in a value that the game needs, such as `Log.Debug("{0}"u8, enemies.Remove(enemy))`.

`Log.MinimumLevel` hides levels while the game runs. It also applies to DNA's own messages, which `MinimumLogLevel` doesn't leave out. It never hides a failed check.

## Checks

When a game uses something in a wrong way, such as a collection after `Destroy()`, a check fails. It writes why at the `critical` level, and ends the game:

```text
19:24:05.478 critical: An ObjectPool was asked for an item that it doesn't have: it was removed, or it's from another ObjectPool.
Process terminated.
Runtime operation halted by call to System.Environment.FailFast(). (0x80131623)
   ...
   at bottlenoselabs.Dna.Framework.Checks.Fail(System.ReadOnlySpan`1<Byte>)
   at bottlenoselabs.Dna.Framework.ObjectPool`1[[MyGame.Enemy, MyGame]].Get(bottlenoselabs.Dna.Framework.Id`1<MyGame.Enemy>)
   at MyGame.Enemies.Attack(bottlenoselabs.Dna.Framework.Id`1<MyGame.Enemy>)
```

The game ends right at the mistake, and the list of calls under it shows where that is. If it went on, the mistake would cause another problem later, far from where it happened. With a debugger attached, the game stops at the check first, so you can look around.

What can fail for reasons a game should handle, such as a missing file or a shader that doesn't compile, doesn't fail a check. It gives back a result with an error, and the game decides what to do.

Release builds keep the checks too, so a mistake a player finds says where it is. They add about 17 KB to a game. To leave them out, set this in the project file:

```xml
<IsEnabledChecks>false</IsEnabledChecks>
```

## Where the log goes

The log goes to the terminal that started the game, on standard error. If there's no terminal, nobody sees it. To keep it in a file, send it there when you start the game:

```bash
./MyGame 2> log.txt
```
