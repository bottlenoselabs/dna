# planetOS

planetOS is the game in `src/cs/games/PlanetOS`: a miniature planet whose air, climate, plants and animals keep each other going. It shows what DNA needs next, and it's where DNA is measured in a game. Players get it from [itch.io](https://bottlenoselabs.itch.io/planetos).

T shows the temperature, C hides the clouds, W shows the wind, and G hides the animals.

## Performance budgets

planetOS holds 60 frames a second at its fastest speed: 256 times real time, which the [in-game editor](../02-making-a-game/13-in-game-editor.md)'s Time section goes up to. A frame then has 17 or 18 of the planet's steps, and at most one of its days.

Each budget is a [share of time](../02-making-a-game/15-profiler.md#budgets). planetOS declares a frame's budget of 16.7 milliseconds, and its blocks have shares of it. The planet's systems have shares of the planet's world:

| Block | Budget | What it is |
|---|---|---|
| `Steps` | 50% of the frame | All of a frame's steps, with `Planet` under it: the planet's [world](../02-making-a-game/12-entities.md), which progresses once a step: its 24,576 cells, and once a day its animals, 5,000 grazers and 400 hunters, the most the planet has in its first 30 years |
| `CellsStep` | None | The temperature, ice, air and plants of each cell |
| `Turning` | 0.1% of `Planet` | The planet turns by a step |
| `Eating` | 0.5% | The grazers are counted in each cell |
| `GrazingStep` | 1% | Each cell's food is shared between its grazers |
| `GrazersStep` | 5% | The grazers eat and move |
| `Hunting` | 2% | The hunters follow the herds, catch grazers, have young and starve |
| `Fates` | 0.5% | The grazers' young are born |
| `Counting` | 2% | The grazers and their herds are counted |
| `Measuring` | 3% | The day's averages of the cells |
| `Blowing` | 2% | The day's temperature of each latitude |
| `WindStep` | 5% | The day's wind in each cell |
| `AirFlowStep` | 1.5% | How much air the wind moves between the cells |
| `State hash` | 5% of the frame | The cells are added to the frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), while input is recorded or replayed |
| `Ui` | 2% of the frame | The windows |
| `Picture` | 2% of the frame | The planet is drawn |

- `CellsStep` and `Turning` run on every step, and the other systems once a day. `CellsStep`, `GrazingStep`, `GrazersStep`, `WindStep` and `AirFlowStep` run on all of the CPU's cores.
- A system's budget is a share of the planet's time in the frames it runs in, so the shares add up to more than all of it.
- `CellsStep` is nearly all of the planet's time, so a share of it says nothing. `Steps` has its budget.

Each budget is in the code, where its block or system is defined.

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
3. In Performance, press Record. Each block's share is beside its budget.

To check the budgets, record a run at 256× with `--record-input`, then replay it with [hard budgets](../02-making-a-game/15-profiler.md#hard-budgets):

```bash
artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS --no-window --replay-input recording.txt --hard-budgets
```

## What it measured

With Zero C#, on a MacBook Air with an Apple M4, without a window, replaying 1,800 frames recorded at 256×. Each block's share over the run, beside its budget:

| Block | Budget | Share |
|---|---|---|
| `Steps` | 50% of the frame | 29% |
| `CellsStep` | None | 93.7% |
| `GrazersStep` | 5% | 3.5% |
| `WindStep` | 5% | 3.4% |
| `Measuring` | 3% | 1.9% |
| `Hunting` | 2% | 1.3% |
| `Counting` | 2% | 1.3% |
| `Blowing` | 2% | 1.1% |
| `AirFlowStep` | 1.5% | 0.9% |
| `State hash` | 5% of the frame | 2.7% |
| `Ui` | 2% of the frame | 0.4% |
| `Picture` | 2% of the frame | 0.3% |

The other systems took at most 0.5% of the planet. In three replays, every block was within its budget.

## Workers and cores

planetOS's [workers](../02-making-a-game/11-workers.md) run on all of the CPU's cores, at the priority of the game's own thread. On an Apple M4 with 4 performance cores and 6 efficiency cores, that's 9 workers, and the game's own thread is the tenth that runs a frame's work.

- **Fewer workers were slower and took more energy:** with 3, which stay on the performance cores, the cells' steps took 7.9 milliseconds, not 5.8, and almost twice the energy.
- **A lower class for the workers** wasn't faster.
- **One worker more or fewer** made little difference.
- **A thread can't be pinned to a core** on a Mac.
- **Windows and Linux** aren't measured.
