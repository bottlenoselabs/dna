# planetOS

planetOS is the game in `src/cs/games/PlanetOS`: a miniature planet whose air, climate, plants and animals keep each other going. It shows what DNA needs next, and it's where DNA is measured in a game. Players get it from [itch.io](https://bottlenoselabs.itch.io/planetos).

T shows the temperature, C hides the clouds, W shows the wind, and G hides the animals.

## Performance budgets

planetOS holds 60 frames a second at its fastest speed: 256 times real time, which the [in-game editor](../02-making-a-game/13-in-game-editor.md)'s Time section goes up to. A frame then has 17 or 18 of the planet's steps, and at most one of its days.

Each budget is the longest that a block of planetOS's code may take in one frame. planetOS declares a frame's budget of 16.7 milliseconds, and the blocks' budgets give out 15 of them:

| Block | Budget, in milliseconds | What it is |
|---|---|---|
| `Steps` | 12 | All of a frame's steps |
| `Air, climate and plants` | 9 | The wait for 18 steps of the 24,576 cells: 0.5 milliseconds a step |
| `Planet` | 3 | A day of the planet's world: the animals, 5,000 grazers and 400 hunters, the most the planet has in its first 30 years, then the day's measuring and wind |
| `Eating` | 0.4 | The grazers are counted in each cell, and each cell's food is shared between them |
| `GrazersStep` | 0.4 | The grazers eat and move, on all of the CPU's cores |
| `Hunting` | 0.5 | The hunters follow the herds, catch grazers, have young and starve |
| `Fates` | 0.3 | The grazers' young are born |
| `Counting` | 0.6 | The grazers and their herds are counted |
| `Measuring` | 0.3 | The day's averages of the cells |
| `Blowing` | 0.5 | The day's wind, from the day's temperatures |
| `State hash` | 1 | The cells are added to the frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), while input is recorded or replayed |
| `Ui` | 1 | The windows |
| `Picture` | 1 | The planet is drawn |

- `Steps` has the two blocks under it, and its budget is their sum.
- `Planet` is the planet's [world](../02-making-a-game/12-entities.md), and the seven after it are its systems, whose budgets add up to its own.

The cells' [jobs](../02-making-a-game/11-jobs.md) have budgets too, for how much of the threads' time their batches may take in a frame. On 8 threads, the 9 milliseconds of the cells' steps are 72 milliseconds of the threads' time, and the three jobs get 69 of them:

| Job | Budget, in milliseconds |
|---|---|
| `AirStep` | 40 |
| `ClimateCellsStep` | 25 |
| `PlantsStep` | 4 |

Each [budget](../02-making-a-game/15-profiler.md#budgets) is in the code, where its block, system or job is defined.

planetOS also declares its [memory](../02-making-a-game/01-game.md#memory-budgets), in `Program.cs`: 192 MB, of which its budgets give out 164 on a Mac:

| Budget | MB | The most that planetOS held, in MB |
|---|---|---|
| `General` | 32 | 21, while it saves pictures |
| `Entities` | 1 | 0.02 |
| `Jobs` | 2 | 0.4 |
| `Frames` | 1 | None |
| `GPU` | 128 | 22, without a window |

## Measuring it

On a Mac, time it as [TEST-7 to TEST-9](02-handbook.md#testing) say. Build planetOS with Zero C#, and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/PlanetOS -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS
```

Then:

1. Open the editor with F1.
2. In Time, choose 256× as the Speed.
3. In Performance, press Record.
4. Leave it for 30 of the planet's years, which is 25,300 frames, or 7 minutes at 60 frames a second.

The `over` column then says in how many frames each block and job took longer than its budget, out of the frames counted beside the Record button.

## What it measured

These times are from before the day's measuring and wind were systems, with the budgets of that time. `Measure` is today's `Measuring`, and `Blowing` wasn't timed.

With Zero C#, on a MacBook Air with an Apple M4, without a window, timed as [TEST-7 and TEST-9](02-handbook.md#testing) say, in 25,469 frames, which is 30 of the planet's years. The times are in milliseconds:

| Block or job | Budget | The slowest of 240 frames, usually | Frames over the budget |
|---|---|---|---|
| `Steps` | 12 | 6.5 | 3 |
| `Air, climate and plants` | 9 | 5.8 | 11 |
| `Planet` | 2.5 | 0.5 | 0 |
| `Eating` | 0.8 | 0.3 | 9 |
| `Hunting` | 0.8 | 0.1 | 0 |
| `Fates` | 0.3 | 0.04 | 0 |
| `Counting` | 0.6 | 0.1 | 0 |
| `Measure` | 0.3 | 0.1 | 3 |
| `Ui` | 1 | 0.1 | 0 |
| `Picture` | 1 | 0.1 | 0 |
| `AirStep` | 40 | 27.2 | 0 |
| `ClimateCellsStep` | 25 | 16.3 | 1 |
| `PlantsStep` | 4 | 1.8 | 0 |

A frame took 5.5 milliseconds on average, and the slowest took 19. Other programs and a warm Mac make the cells' steps go over their budgets. `Eating` and `Measure`, which wait for a job, go over too.

## Workers and cores

planetOS's [workers](../02-making-a-game/11-jobs.md#workers) run on all of the CPU's cores, at the priority of the game's own thread. On an Apple M4 with 4 performance cores and 6 efficiency cores, that's 9 workers, and the game's own thread is the tenth that runs a frame's work.

- **Fewer workers were slower and took more energy:** with 3, which stay on the performance cores, the cells' steps took 7.9 milliseconds, not 5.8, and almost twice the energy.
- **A lower class for the workers** wasn't faster.
- **One worker more or fewer** made little difference.
- **A thread can't be pinned to a core** on a Mac.
- **Windows and Linux** aren't measured.
