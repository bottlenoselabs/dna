# DNA Studio

DNA Studio is an app next to your game. It starts the game, and makes sounds and chats with Claude, Anthropic's AI model. Cook its assets once, then start it:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/production/studio/Dna.Studio
dotnet run --project src/cs/production/studio/Dna.Studio
```

## Starting a game

Choose one of the games in `src/cs/games`, at the left of the toolbar. Play and Test cook its assets and build it first, and the status bar says how far they are:

- **Play** opens the game in a window of its own. On a Mac, it shows the game in the middle of DNA Studio instead, unless you record it or turn off **Show Game in DNA Studio** in the Playback menu.
- **Take control,** above the game's picture, gives it the keys and the mouse. Press Shift+Esc to give them back to DNA Studio.
- **Test** plays 600 frames without a window, and the status bar says how the game ended.

While a game that you started with Play runs, **Pause** is in Play's place. **Step Forward** pauses it too, after one more [step](03-time.md) of its clock, and the status bar says which step it's at. A game that's being recorded or replayed can't be paused.

A game answers these buttons, and can be shown in DNA Studio, when it gives DNA Studio its clock on every frame, before the clock's `Advance`:

```csharp
App.UpdateClock(ref clock);
```

For its performance, memory and entities, its project file also lists DNA Studio's [plugin](14-plugins.md), which a game built with .NET doesn't have:

```xml
<ItemGroup>
  <Plugin Include="../../production/studio/Dna.Studio.Plugin/Dna.Studio.Plugin.csproj" Host="" />
</ItemGroup>
```

**Capture Frame,** in the Assistant menu or with F1, takes the picture of a game that's shown in DNA Studio, and pauses the game. Claude gets the picture with your next message, unless you press **Remove**.

**Stop** ends what's running, and so does closing DNA Studio. A game that hangs ends when Stop is pressed again.

The **Diagnostics** panel has the messages of building, cooking and playing, and starts empty with each game. Click one to read or copy all of it. The terminal that DNA Studio was started from has them too.

## Hot reload

While a game started with **Play** runs, DNA Studio watches its `assets/raw` folders and re-cooks changed files with Assetyard. When the game was built with Zero C# and has hot-reload libraries, DNA Studio also runs WatchCode to rebuild them when `.cs` or `.csproj` files change.

- **Status bar:** Click the hot reload control at the left of the status bar to turn hot reload on or off, see what is being watched, and list the last 8 reloads and failures.
- **Errors:** Failures stay in the status bar until fixed. Click **Show** in the popover to open the errors in **Diagnostics**.
- **Success:** A reload shows in the status bar for 5 seconds, then returns to **Hot reload on**.

## Performance and memory

The **Performance**, **Memory** and **Snapshots** tabs sit next to **Diagnostics** at the bottom of DNA Studio. When either of the first two is visible and a game started with **Play** is running, DNA Studio asks the game for its profiler and memory statistics every quarter second.

- **Performance:** Toggle **Record** to start or stop the profiler, filter blocks by budget or short duration, and inspect frame time, blocks, jobs, and workers.
- **Memory:** Inspect total memory usage, budget limits and peaks, the memory history plot, and per-allocator statistics.
- **Snapshots:** See each [memory snapshot](01-game.md#memory-budgets) that the game saves, and tick one to see what's in it, or two to see what changed between them. Open an allocator to see the lines of code that allocated its memory. The snapshots stay until another run saves its first.

## Entities

The **Entities** tab sits next to **Recordings** at the left of DNA Studio. While it is visible and a game started with **Play** is running, DNA Studio inspects the game's worlds, systems, singletons, tables, and paged entities, and can destroy an entity.

It can't destroy one that [the game keeps](12-entities.md#making-and-changing-entities), or any in a multiplayer client or while the game records or replays.

Click something in the game's picture to select its entity, playing or paused, but not after **Take control**. The game outlines the one that's selected, there or in the tab. arenaOS and planetOS can do this, and your game can too:

```csharp
if (StudioSelection.TryTakeClick(out var click))
{
    var position = camera.GetWorldPosition(click - gameArea.Position, gameArea.Size);
    StudioSelection.Select(world, Sprites.FindAt(world, position, camera, stepFraction));
}

if (Sprites.TryGetBounds(world, StudioSelection.Entity, camera, stepFraction, out var bounds))
{
    var topLeft = camera.GetPositionInImage(new Vector2(bounds.Minimum.X, bounds.Maximum.Y), gameArea.Size);
    var bottomRight = camera.GetPositionInImage(new Vector2(bounds.Maximum.X, bounds.Minimum.Y), gameArea.Size);
    StudioSelection.AddOutline(gameArea.Position + topLeft, gameArea.Position + bottomRight, gameArea);
}
```

Pause the game, then press **Show in Game** to move its camera to the selected entity. Your game moves its own camera, and one that follows the player stays on the entity until the clock goes on:

```csharp
if (StudioSelection.TryTakeShow(out var entity) && entity.Has<WorldTransform>())
{
    camera.Position = entity.Get<WorldTransform>().GetDrawnMatrix(stepFraction).Translation;
}
```

## Recording and replaying

Turn on **Record** before Play to write down the game's [input](02-input.md#recording-and-replaying), and play it again later from the Recordings panel:

- **Replay** plays the chosen recording, and says if the game no longer plays the same, such as after its code changed.
- **Save as Text** writes a `.txt` of it beside it, to read or change. Replay plays that too.

Recordings are in the game's `recordings` folder, which Git ignores. One made elsewhere is listed when you put it there, if its name ends in `.recording` or `.txt`. **Everything typed in the game is in its recording,** so don't share one with something private in it.

## Signing in to Claude

Sounds and the chat need [Claude Code's `claude` command](https://code.claude.com/docs/en/setup), which its VS Code extension doesn't add. Sign in once, in a terminal:

```bash
claude auth login
```

Questions count towards the limits of your Claude plan. If `ANTHROPIC_API_KEY` is set, Claude Code uses that key instead, and bills them to it.

- **Claude sees only the frames that you send.** It can't read files or run anything.
- **What you type goes to Anthropic,** and so does a captured frame that you send, with the path of the project, your operating system and the date. Each chat is kept in Claude Code's folder on your computer.

## Making a sound

1. Describe it, such as "a short laser that falls in pitch", and press Enter. Claude writes a [`.sound.json` file](17-sounds.md#describing-a-sound), and you hear it, [on macOS](17-sounds.md).
2. Describe it again until you like it. **Play** plays the last one again.
3. Give it a name, such as `laser`, and press **Keep in the game**. It goes in the chosen game's `assets/raw/sounds`, and the game's code can play it.

- **Your game's sounds are locked.** One with the same name is never changed.
- **`laser.origin.json`,** beside the sound, says how it was made: your description, the model, the date and a hash of the file. Commit it with the sound.
