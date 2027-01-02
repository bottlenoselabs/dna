# planetOS

planetOS is the game in `src/cs/games/PlanetOS`: a miniature planet whose air, climate, plants and animals keep each other going. It shows what DNA needs next, and it's where DNA is measured in a game. Players get it from [itch.io](https://bottlenoselabs.itch.io/planetos).

It has a main menu, a pause menu and settings, as [arenaOS](06-arenaos.md#what-it-has-today) does. While playing, T shows the temperature, C hides the clouds, W shows the wind, G hides the animals, and `` ` `` opens the debug menu, which has the profiler's [time history](../02-making-a-game/15-profiler.md#time-history).

The planet is saved when the game closes, and goes on the next time, except in a browser. "Start over" in the settings starts it again from its first day.

Zoom out to see the planet's solar system, whose sun, planets and moons are [entities](../02-making-a-game/12-entities.md) too. It's random, from a seed.

## Performance budgets

planetOS holds 60 frames a second at its fastest speed: 256 times real time. A frame then has 17 or 18 of the planet's steps, and at most one of its days.

Each budget is a [share of the frame](../02-making-a-game/15-profiler.md#budgets), which planetOS declares as 16.7 milliseconds:

| Block | Budget | What it is |
|---|---|---|
| `Steps` | 72% | All of a frame's steps, with `Solar system` under it: the game's [world](../02-making-a-game/12-entities.md), which progresses once a step: its 24,576 cells, and once a day its animals, 5,000 grazers and 400 hunters, the most the planet has in its first 30 years |
| `CellsStep` | 53% | The temperature, ice, air and plants of each cell |
| `Turning` | 0.5% | The planet turns by a step |
| `Orbiting` | 0.5% | The solar system's planets and moons move by a step |
| `Eating` | 0.5% | The grazers are counted in each cell |
| `GrazingStep` | 0.5% | Each cell's food is shared between its grazers |
| `GrazersStep` | 3.5% | The grazers eat and move |
| `Hunting` | 2.5% | The hunters follow the herds, catch grazers, have young and starve |
| `Fates` | 2% | The grazers' young are born |
| `Counting` | 2% | The grazers and their herds are counted |
| `Measuring` | 2% | The day's averages of the cells |
| `Blowing` | 1% | The day's temperature of each latitude |
| `WindStep` | 3% | The day's wind in each cell |
| `AirFlowStep` | 1% | How much air the wind moves between the cells |
| `State hash` | 6% | The world is added to the frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), while input is recorded or replayed |
| `Ui` | 6% | The windows |
| `Image` | 6% | What's drawn of the planet, its solar system and the Ui is copied into the GPU's memory |
| `Draw job` | 1% | The planet, its solar system and the Ui are drawn, beside the next frame's update |

- `CellsStep`, `Turning` and `Orbiting` run on every step, and the other systems once a day. `CellsStep`, `GrazingStep`, `GrazersStep`, `WindStep` and `AirFlowStep` run on all of the CPU's cores.
- The systems' budgets add up to 72%, inside `Steps`.

Each budget is in the code, where its block or system is defined.

planetOS also declares its [memory](../02-making-a-game/01-game.md#memory-budgets), in `Program.cs`: 448 MB, of which its budgets give out 442 on a Mac:

| Budget | MB | The most that planetOS held, in MB |
|---|---|---|
| `General` | 32 | 8.2, while it records its input |
| `Entities` | 32 | 26, while it reads a saved planet |
| `Jobs` | 2 | 0.4 |
| `GPU` | 376 | 360 in full screen at 4K on Windows and Linux, calculated |

## Measuring it

On a Mac, time it as [TEST-7 to TEST-9](02-handbook.md#testing) say. Build planetOS and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/PlanetOS -c Release
artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS
```

To check the budgets, record a run at 256× with `--record-input`, then replay it with [hard budgets](../02-making-a-game/15-profiler.md#hard-budgets):

```bash
artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS --no-window --replay-input recording.txt --hard-budgets
```

## What it measured

With Zero C#, on a MacBook Air with an Apple M4, [without a window](../02-making-a-game/01-game.md#without-a-window), so as fast as it can, started with `taskpolicy -a`, replaying 1,800 frames recorded at 256×. Each block's share of the frame, in the frames it ran in, in three replays, beside its budget:

| Block | Budget | Share |
|---|---|---|
| `Steps` | 72% | 20.3% to 21% |
| `CellsStep` | 53% | 18.4% to 19.1% |
| `WindStep` | 3% | 1.1% to 1.2% |
| `GrazersStep` | 3.5% | 1% |
| `Measuring` | 2% | 0.6% |
| `Hunting` | 2.5% | 0.4% |
| `Counting` | 2% | 0.4% |
| `Blowing` | 1% | 0.4% |
| `AirFlowStep` | 1% | 0.3% |
| `State hash` | 6% | 2.8% |
| `Ui` | 6% | 0.5% |

The other systems took at most 0.2% of the frame. Every replay was within its budgets, at thermal level 0, with a load average of 2.9 to 4.2.

## Workers and cores

planetOS's [workers](../02-making-a-game/11-workers.md) run on all of the CPU's cores, at the priority of the game's own thread. On an Apple M4 with 4 performance cores and 6 efficiency cores, that's 9 workers, and the game's own thread is the tenth that runs a frame's work.

- **Fewer workers were slower and took more energy:** at 60 frames a second and thermal level 0, the cells' steps took 5.2 milliseconds with 3 workers, which stay on the performance cores, and 4.1 with 9. With 3, a frame took 1.5 times the energy.
- **A lower class for the workers** wasn't faster.
- **One worker more or fewer** made little difference.
- **A thread can't be pinned to a core** on a Mac.
- **Windows and Linux** aren't measured.
