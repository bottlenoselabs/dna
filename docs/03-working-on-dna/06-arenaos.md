# arenaOS

arenaOS is the game in `src/cs/games/ArenaOS`: a 2D arena shooter. It's the game that [DNA Engine 2D](../02-making-a-game/16-engine-2d.md) is made for, so each part of the engine lands with the part of arenaOS that uses it, as the [roadmap](../01-start-here/02-roadmap.md) says.

## What it has today

One character, in an arena whose walls are a map of tiles, and its bullets:

| The player | What happens |
|---|---|
| A and D | The character runs left and right |
| W or Space | It jumps, when it's on the ground |
| The mouse | It aims at where the mouse points, and faces that way |
| The left mouse button, held | It shoots 10 bullets a second toward where it aims |
| F1 | The [in-game editor](../02-making-a-game/13-in-game-editor.md) shows or hides |
| Escape | The game ends |

- **The arena is 1,280 units wide and 720 high,** with walls 32 units thick. The camera shows 720 units up the screen, around the arena's middle, so a unit is a pixel in a picture 720 pixels high.
- **Its walls are a [tile map](../02-making-a-game/16-engine-2d.md#tile-maps)** of 80 by 45 tiles, each 16 units wide and high, with walls two tiles thick. Behind everything is a backdrop, a second tile map of 256 by 256 tiles, far larger than what the camera shows. Both use one tile set of two tiles.
- **The tiles are only drawn.** The character and the bullets stop at a box, the singleton `Walls`, that's as large as the inside of the walls. What they collide with stays apart from what's drawn: when the engine has collision, the arena gets shapes of its own for it.
- **Its world is `Arena`.** A character has `Controls`, what it's asked to do, and the player's are written from the keyboard and the mouse before each step. `Running` moves the characters, `Shooting` aims them and makes their bullets, and `Flying` moves the bullets and ends those that reach a wall. Then the engine's systems place everything for the renderer.
- **It moves in steps of a sixtieth of a second,** with a [`GameClock`](../02-making-a-game/03-time.md). Each frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same) has the step's number, where the character is and how fast it moves, and where every bullet is, so a recording that .NET makes replays the same with Zero C#.
- **Its pictures are made in code,** the tile set too, in `Screen/Pictures.cs`, until Assetyard cooks pictures.

Collision comes next, with shapes of its own for the arena, slopes too, then more characters, and bullets that hit them.

## Performance goals

arenaOS is made to hold 60 frames a second with 10,000 bullets at once, far more than one character shoots, so that it has room for more characters and for particles. Each goal is the longest that a block of code may take in one frame, on a Mac with an Apple M4, with Zero C#:

| Block | Goal, in milliseconds | What it is |
|---|---|---|
| `Flying` | 0.5 | 10,000 bullets move a step, and those that reach a wall end |
| `WorldTransformUpdating` | 0.5 | The engine places the 10,000 bullets in the world |
| `Sprites` | 1 | The engine writes their sprites into the GPU's memory |
| `Draw order` | 0.3 | The engine sorts them into the order they're drawn in |
| `Tile maps` | 0.2 | The engine finds and draws the tiles that the camera sees, of the walls and the backdrop |

- **The last four are [DNA Engine 2D's own goals](../02-making-a-game/16-engine-2d.md#performance-goals),** which a game that's made with it has to meet too.
- **`Running` and `Shooting` have no goal yet.** There's one character, so there's nothing to measure them with until the game has more.
- **One character can't shoot 10,000 bullets,** so the in-game editor has a cheat for it. Its Arena section says how many bullets there are, and its Bullet storm checkbox makes up to 256 bullets a step in the arena's middle, each turned by the same angle from the one before and at one of 8 speeds, until there are 10,000. While it's ticked, the system `Storming` makes a new bullet for each one that ends.

`Goals.cs` gives the goals to the [profiler](../02-making-a-game/15-profiler.md#goals) before the first frame, in a game built with it.

## Measuring it

Build arenaOS with Zero C#, and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/ArenaOS -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Games.ArenaOS/release/Games.ArenaOS
```

Then:

1. Open the editor with F1.
2. In Arena, tick Bullet storm.
3. In Performance, press Start.
4. Leave it for a minute, which is 3,600 frames at 60 frames a second.

The `over` column then says in how many frames each block took longer than its goal, out of the frames counted beside the Stop button.

## What it measured

With Zero C#, on a Mac with an Apple M4, without a window, started with `taskpolicy -a`, as [TEST-7](02-handbook.md#testing) says, in 3,700 frames of one step each, with the storm on from frame 23. There were six runs, all beside another checkout's work, with a load average of 4 to 6, and the Mac's thermal level at 0, its lowest, which [TEST-9](02-handbook.md#testing) asks for. The times are in milliseconds, from the fastest run to the slowest:

| Block | Goal | On average | The slowest of 240 frames | Frames over the goal |
|---|---|---|---|---|
| `Flying` | 0.5 | 0.02 | 0.02 to 0.23 | 0 |
| `WorldTransformUpdating` | 0.5 | 0.01 | 0.01 to 0.03 | 0 |
| `Sprites` | 1 | 0.04 | 0.05 to 0.26 | 0 |
| `Draw order` | 0.3 | 0.08 to 0.09 | 0.10 to 0.74 | 0 to 4 |
| `Tile maps` | 0.2 | 0.0006 | 0.001 to 0.007 | 0 |

A frame took 0.51 to 0.57 milliseconds on average, of which the world's step, `Arena`, took 0.08 to 0.09.

- **The tile maps cost a frame nothing that shows.** A frame took 0.51 to 0.56 milliseconds on average in three runs with neither tile map drawn, made in turns with three of these. The backdrop's size doesn't count either: see [what the engine measured](../02-making-a-game/16-engine-2d.md#what-it-measured).
- **Making the storm's bullets takes longer than moving all of them.** `Storming` took 0.04 to 0.05 milliseconds a frame for the 80 or so bullets that it made in place of those that ended, and `WorldTransformAdding`, the engine's system that gives each new one its place in the world, took 0.01.
- **The bullets have no parent,** so the engine places them faster than the Orbits example's moons, which took 0.16 milliseconds, and they have one depth and one blend, so their order is sorted faster too.
- **Other programs make the draw order go over,** as they do [in the Orbits example](../02-making-a-game/16-engine-2d.md#what-it-measured). `Draw order` was over its goal in 4 frames of one run and 2 of another, out of 3,700. In six more runs of each, made in turns as the Mac warmed up, the game as it was before it had tile maps was over in 2 frames of one run, and this one in 1 and 2 frames of two.
- **It isn't measured on a quiet Mac yet.**
