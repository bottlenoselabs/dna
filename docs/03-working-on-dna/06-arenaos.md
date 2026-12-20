# arenaOS

arenaOS is the game in `src/cs/games/ArenaOS`: a 2D arena shooter. It's the game that [DNA Engine 2D](../02-making-a-game/16-engine-2d.md) is made for: each part of the engine lands with the part of arenaOS that uses it.

## What it has today

One character, in an arena with walls and platforms, and its bullets:

| The player | What happens |
|---|---|
| A and D | The character runs left and right |
| W or Space | It jumps, when it's on the ground |
| The mouse | It aims at where the mouse points, and faces that way |
| The left mouse button, held | It shoots 10 bullets a second toward where it aims |
| F1 | The [in-game editor](../02-making-a-game/13-in-game-editor.md) shows or hides |
| Escape | The game ends |

- **Its walls and platforms are a [tile map](../02-making-a-game/16-engine-2d.md#tile-maps),** in front of a backdrop that's another. The tiles are only drawn: `Arena` has a list of blocks, and makes each block's tiles and its [collision box](../02-making-a-game/16-engine-2d.md#collision) from it.
- **Its world is `Arena`.** `Running` moves the characters and stops them at the blocks, `Shooting` aims them and makes their bullets, and `Flying` moves the bullets and ends those that reach a block.
- **It moves in steps of a sixtieth of a second,** with a [`GameClock`](../02-making-a-game/03-time.md).
- **Its pictures are made in code,** in `Screen/Pictures.cs`.

## Performance budgets

arenaOS is made to hold 60 frames a second with 10,000 bullets at once. Each budget is the longest that a block of code may take in one frame, on a Mac with an Apple M4, with Zero C#:

| Block | Budget, in milliseconds | What it is |
|---|---|---|
| `Flying` | 0.5 | 10,000 bullets move a step, and those that reach a wall or a platform end |
| `WorldTransformUpdating` | 0.5 | The engine places the 10,000 bullets in the world |
| `Sprites` | 1 | The engine writes their sprites into the GPU's memory |
| `Draw order` | 0.3 | The engine sorts them into the order they're drawn in |
| `Tile maps` | 0.2 | The engine finds and draws the tiles that the camera sees, of the walls and the backdrop |

- **The last four are [DNA Engine 2D's own budgets](../02-making-a-game/16-engine-2d.md#performance-budgets),** which a game that's made with it has to meet too.
- **`Running` and `Shooting` have no budget,** because there's only one character to measure them with.
- **One character can't shoot 10,000 bullets,** so the in-game editor has a cheat for it: the Bullet storm checkbox in its Arena section, which fills the arena with 10,000.

`Budgets.cs` gives the budgets to the [profiler](../02-making-a-game/15-profiler.md#budgets) before the first frame, in a game built with it.

## Measuring it

On a Mac, time it as [TEST-7 to TEST-9](02-handbook.md#testing) say. Build arenaOS with Zero C#, and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/ArenaOS -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Games.ArenaOS/release/Games.ArenaOS
```

Then:

1. Open the editor with F1.
2. In Arena, tick Bullet storm.
3. In Performance, press Record.
4. Leave it for a minute, which is 3,600 frames at 60 frames a second.

The `over` column then says in how many frames each block took longer than its budget, out of the frames counted beside the Record button.

## What it measured

With Zero C#, on a Mac with an Apple M4, without a window, started with `taskpolicy -a`, as [TEST-7](02-handbook.md#testing) says. The Mac's thermal level was 0, in six runs of 3,700 frames with the storm on. The times are in milliseconds, from the fastest run to the slowest:

| Block | Budget | On average | The slowest of 240 frames | Frames over the budget |
|---|---|---|---|---|
| `Flying` | 0.5 | 0.14 | 0.15 to 0.16 | 0 |
| `WorldTransformUpdating` | 0.5 | 0.01 | 0.01 to 0.02 | 0 |
| `Sprites` | 1 | 0.04 | 0.04 to 0.06 | 0 |
| `Draw order` | 0.3 | 0.08 to 0.09 | 0.09 to 0.11 | 0 |
| `Tile maps` | 0.2 | 0.0006 | 0.001 to 0.007 | 0 |

A frame took 0.72 to 0.77 milliseconds on average. Other programs were busy in every run. It isn't measured on a quiet Mac.
