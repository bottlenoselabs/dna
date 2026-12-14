# Logging

`Log` writes messages to the terminal:

```csharp
Log.Info("{0} joined, {1} players"u8, name, count);
```

```text
19:24:05.478 info: Ada joined, 3 players
```

Text is UTF-8, and logging makes no garbage. A message can have up to 6 values, each with a format, such as `{0:F2}`. A message without values is written as it is, so it can have braces. A message that's longer than 4096 bytes is cut, and ends with "…".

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

`Log.MinimumLevel` hides levels while the game runs. It also applies to DNA's own messages, which `MinimumLogLevel` doesn't leave out.

## Checks

When a game uses something in a wrong way, such as a collection after `Destroy()`, a check writes an error that says why. Some checks cost too much for players' builds, so Release builds leave them out. To keep them in a Release build, set this in the project file:

```xml
<IsEnabledChecks>true</IsEnabledChecks>
```

## Where the log goes

The log goes to the terminal that started the game, on standard error. If there's no terminal, nobody sees it. To keep it in a file, send it there when you start the game:

```bash
./MyGame 2> log.txt
```
