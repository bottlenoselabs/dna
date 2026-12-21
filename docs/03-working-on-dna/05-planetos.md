# planetOS

planetOS is the game in `src/cs/games/PlanetOS`: a miniature planet whose air, climate, plants and animals keep each other going. It shows what DNA needs next, and it's where DNA is measured in a game. Players get it from [itch.io](https://bottlenoselabs.itch.io/planetos).

T shows the temperature, C hides the clouds, W shows the wind, and G hides the animals.

## Performance budgets

planetOS holds 60 frames a second at its fastest speed: 256 times real time, which the [in-game editor](../02-making-a-game/13-in-game-editor.md)'s Time section goes up to. A frame then has 17 or 18 of the planet's steps, and at most one of its days.

Each budget is the longest that a block of planetOS's code may take in one frame. planetOS declares a frame's budget of 16.7 milliseconds, and the blocks' budgets give out 15 of them:

| Block | Budget, in milliseconds | What it is |
|---|---|---|
| `Steps` | 12 | All of a frame's steps |
| `Planet` | 12 | The planet's [world](../02-making-a-game/12-entities.md), which progresses once a step: its 24,576 cells, and once a day its animals, 5,000 grazers and 400 hunters, the most the planet has in its first 30 years |
| `CellsStep` | 8.9 | The temperature, ice, air and plants of each cell |
| `Turning` | 0.1 | The planet turns by a step |
| `Eating` | 0.1 | The grazers are counted in each cell |
| `GrazingStep` | 0.1 | Each cell's food is shared between its grazers |
| `GrazersStep` | 0.6 | The grazers eat and move |
| `Hunting` | 0.4 | The hunters follow the herds, catch grazers, have young and starve |
| `Fates` | 0.3 | The grazers' young are born |
| `Counting` | 0.3 | The grazers and their herds are counted |
| `Measuring` | 0.3 | The day's averages of the cells |
| `Blowing` | 0.2 | The day's temperature of each latitude |
| `WindStep` | 0.5 | The day's wind in each cell |
| `AirFlowStep` | 0.2 | How much air the wind moves between the cells |
| `State hash` | 1 | The cells are added to the frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), while input is recorded or replayed |
| `Ui` | 1 | The windows |
| `Picture` | 1 | The planet is drawn |

- `Steps` has `Planet` under it, and `Planet` has its systems, whose budgets add up to its own.
- `CellsStep` and `Turning` run on every step, and the other systems once a day. `CellsStep`, `GrazingStep`, `GrazersStep`, `WindStep` and `AirFlowStep` run on all of the CPU's cores.

Each [budget](../02-making-a-game/15-profiler.md#budgets) is in the code, where its block or system is defined.

planetOS also declares its [memory](../02-making-a-game/01-game.md#memory-budgets), in `Program.cs`: 192 MB, of which its budgets give out 179 on a Mac:

| Budget | MB | The most that planetOS held, in MB |
|---|---|---|
| `General` | 32 | 21, while it saves pictures |
| `Entities` | 16 | 10 |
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

With Zero C#, on a MacBook Air with an Apple M4, without a window, timed as [TEST-7 and TEST-9](02-handbook.md#testing) say, in 25,300 frames, which is 30 of the planet's years. It started at rest and ended warm, at thermal level 2. The times are in milliseconds, beside the budgets they were timed against:

| Block | Budget | A frame, on average | Frames over the budget |
|---|---|---|---|
| `Steps` | 12 | 6.6 | 92 |
| `CellsStep` | 8.9 | 6.2 | 593 |
| `GrazersStep` | 0.6 | 0.09 | 5 |
| `Hunting` | 0.3 | 0.07 | 212 |
| `Measuring` | 0.3 | 0.06 | 6 |
| `WindStep` | 0.5 | 0.1 | 41 |
| `AirFlowStep` | 0.1 | 0.03 | 126 |
| `State hash` | 1 | 0.7 | 60 |
| `Ui` | 1 | 0.1 | 0 |
| `Picture` | 1 | 0.06 | 0 |

A frame took 7.5 milliseconds on average. The other systems were under 0.05 milliseconds a frame on average, and over their budgets in at most 14 frames.

## Workers and cores

planetOS's [workers](../02-making-a-game/11-jobs.md#workers) run on all of the CPU's cores, at the priority of the game's own thread. On an Apple M4 with 4 performance cores and 6 efficiency cores, that's 9 workers, and the game's own thread is the tenth that runs a frame's work.

- **Fewer workers were slower and took more energy:** with 3, which stay on the performance cores, the cells' steps took 7.9 milliseconds, not 5.8, and almost twice the energy.
- **A lower class for the workers** wasn't faster.
- **One worker more or fewer** made little difference.
- **A thread can't be pinned to a core** on a Mac.
- **Windows and Linux** aren't measured.
