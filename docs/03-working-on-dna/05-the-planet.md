# The Planet

The Planet is the game in `src/cs/games/Planet`: a miniature planet whose air, climate, plants and animals keep each other going. It shows what DNA needs next, as the [roadmap](../01-start-here/03-roadmap.md) says, and it's where DNA is measured in a game. Players know it as earthOS, its name on the window, the app and [itch.io](https://bottlenoselabs.itch.io/earthos); the code and these docs call it the Planet.

## Performance goals

The Planet holds 60 frames a second at its fastest speed: 256 times real time, which the [in-game editor](../02-making-a-game/13-in-game-editor.md)'s Time section goes up to. A frame then has 17 or 18 of the planet's steps, and at most one of its days.

Each goal is the longest that a block of the Planet's code may take in one frame. Together they take 15 milliseconds of a frame's 16.7:

| Block | Goal, in milliseconds | What it is |
|---|---|---|
| `Steps` | 12 | All of a frame's steps |
| `Air, climate and plants` | 9 | The wait for 18 steps of the 24,576 cells: 0.5 milliseconds a step |
| `Planet` | 2.5 | A day of the animals: 5,000 grazers and 400 hunters, the most the planet has in its first 30 years |
| `Eating` | 0.8 | The grazers eat |
| `Hunting` | 0.8 | The hunters follow the herds, catch grazers, have young and starve |
| `Fates` | 0.3 | The grazers' young are born |
| `Counting` | 0.6 | The grazers and their herds are counted |
| `Measure` | 0.3 | The day's averages of the cells |
| `State hash` | 1 | The cells are added to the frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), while input is recorded or replayed |
| `Ui` | 1 | The windows |
| `Picture` | 1 | The planet is drawn |

- `Steps` has the three blocks under it, and 0.2 milliseconds for the rest, such as the day's wind, which has no goal of its own.
- `Planet` is the planet's [world](../02-making-a-game/12-entities.md), and the four after it are its systems.

The cells' [jobs](../02-making-a-game/11-jobs.md) have goals too, for how much of the threads' time their batches may take in a frame. On 8 threads, the 9 milliseconds of the cells' steps are 72 milliseconds of the threads' time, and the three jobs get 69 of them:

| Job | Goal, in milliseconds |
|---|---|
| `AirStep` | 40 |
| `ClimateCellsStep` | 25 |
| `PlantsStep` | 4 |

`Goals.cs` gives them to the [profiler](../02-making-a-game/15-profiler.md#goals) before the first frame, in a game built with it.

## Measuring it

Build the Planet with Zero C#, and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/Planet -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Games.Planet/release/Games.Planet
```

Then:

1. Open the editor with F1.
2. In Time, choose 256× as the Speed.
3. In Performance, press Start.
4. Leave it for 30 of the planet's years, which is 25,300 frames, or 7 minutes at 60 frames a second.

The `over` column then says in how many frames each block and job took longer than its goal, out of the frames counted beside the Stop button.

## What it measured

With Zero C#, on a Mac with an Apple M4, without a window, started with `taskpolicy -a`, as [TEST-7](02-handbook.md#testing) says, in 25,469 frames, which is 30 of the planet's years. Other programs used less than one of the Mac's ten cores. The times are in milliseconds:

| Block or job | Goal | The slowest of 240 frames, usually | Frames over the goal |
|---|---|---|---|
| `Steps` | 12 | 7.7 | 272 |
| `Air, climate and plants` | 9 | 7.1 | 357 |
| `Planet` | 2.5 | 0.7 | 10 |
| `Eating` | 0.8 | 0.4 | 22 |
| `Hunting` | 0.8 | 0.2 | 0 |
| `Fates` | 0.3 | 0.1 | 0 |
| `Counting` | 0.6 | 0.2 | 0 |
| `Measure` | 0.3 | 0.1 | 10 |
| `Ui` | 1 | 0.1 | 0 |
| `Picture` | 1 | 0.1 | 0 |
| `AirStep` | 40 | 28.0 | 0 |
| `ClimateCellsStep` | 25 | 17.3 | 7 |
| `PlantsStep` | 4 | 1.9 | 1 |

A frame took 5.8 milliseconds on average, and the slowest took 39.

- **`Hunting`, `Fates` and `Counting` are within their goals in every frame,** in two runs of the same 30 years. In the slowest frame of 240, `Counting` usually takes 0.15 to 0.23 milliseconds, and it took up to 0.42. `Fates` usually takes 0.05 to 0.07, and took up to 0.15. `Hunting` usually takes 0.15 to 0.22, and took up to 0.52.
- **The Mac's speed changes from run to run.** The planet does the same work in every run, and a frame took 5.8 milliseconds on average in one and 7.7 in the other, where the game used half the power. The table has the faster run.
- **Other programs make the cells' steps go over.** In the two runs, `Air, climate and plants` was over its goal in 357 and 1,235 frames, and `Steps` in 272 and 823. In five earlier runs, on a day when the Mac had less to do, they were over in 7 to 33 frames and in 2 to 12.
- **`Eating` and `Measure`, which wait for a job, went over too:** `Eating` in 22 and 98 frames, and `Measure` in 10 and 33, and they took up to 12 milliseconds. In the five earlier runs, `Eating` was over in at most 2 frames.
- **The state hash** isn't made without a recording or a replay. In the replays it took up to 0.8 milliseconds.

## Workers and cores

The Planet's [workers](../02-making-a-game/11-jobs.md#workers) run on all of the CPU's cores, at the priority of the game's own thread. On a Mac with an Apple M4, which has 4 performance cores and 6 efficiency cores, that's 9 workers, and the game's own thread is the tenth that runs a frame's work: a thread for each core. Fewer workers were slower and took more energy, a lower class for them wasn't faster, and one worker more or fewer made little difference.

With Zero C#, without a window, started with `taskpolicy -a`, at 256 times real time, while other programs used about one of the Mac's cores or less. First with a frame every 18.6 milliseconds, as a window paces them, in 900 frames, twice:

| Workers | `Air, climate and plants`, in milliseconds | Frames over its goal | The CPU's energy for a frame, in millijoules |
|---|---|---|---|
| 9 | 5.8 | 0 and 5 | 55 |
| 5 | 6.7 | 0 and 0 | 76 |
| 3, which stay on the performance cores | 7.9 | 26 and 31 | 100 |

Then as fast as the Mac goes, in 2,000 frames, three times. The times are in milliseconds:

| Workers | A frame | `Air, climate and plants` | Frames over its goal |
|---|---|---|---|
| 9, at the game's priority | 5.6 | 4.8 | 0, 0 and 0 |
| 9, at macOS's user-initiated class, one below the game's | 5.8 | 4.8 | 7, 0 and 0 |
| 3 at the game's priority, and 6 at macOS's utility class | 5.9 | 5.1 | 1, 0 and 0 |
| 3 at the game's priority, and 6 at macOS's background class | 8.0 | 7.2 | 20, 24 and 64 |
| 5 | 7.0 | 6.1 | 0, 0 and 0 |
| 3 | 8.9 | 8.2 | 24, 387 and 870 |

- **The efficiency cores make a frame's work faster and cheaper.** A batch of cells takes 11 microseconds on a performance core and about 20 on an efficiency core. The workers take batches as they're free, so a slower core takes fewer and holds nothing up.
- **A light load costs about the same with 9 workers as with 3.** At 1, 16 and 64 times real time, a frame took 0.5, 1.5 and 6 millijoules, which is 0.02, 0.08 and 0.3 watts, and the two were within 7% of each other. macOS runs the threads on the efficiency cores at a low speed by itself. Without workers, the game's thread took 21 millijoules a frame at 64 times, on a performance core.
- **A lower class for the workers doesn't make a frame faster.** With 6 of them at the utility class, a frame took 5% longer, for 4% less energy. At the background class a batch takes 43 microseconds, and the slow batches hold each step up.
- **One worker more or fewer makes little difference.** In runs of their own, a frame took 5.2, 5.2, 5.1 and 5.2 milliseconds with 8, 9, 10 and 11 workers. Ten workers, one for each core beside the game's thread, made a frame up to 3% shorter than nine did in six of seven pairs of runs, and 4% longer in the seventh, for about 1% less energy. Beside two busy programs a frame took 6.5 milliseconds with either, and beside four it took from 8 to 12.
- **A thread can't be pinned to a core on a Mac:** macOS answers that it isn't supported. Three workers, which stay on the performance cores, are the closest to it.
- **With other programs busy, more workers help less.** Beside two programs that each keep a core busy, a frame took 6.7 milliseconds with 9 workers and 8.1 with 3. Beside four, it took 9.3 and 9.1.
- **Windows and Linux aren't measured.** There the workers have the priority that the system gives the game.
- **Each setting got slower from one round to the next:** with 9 workers, a frame took 5.5, 5.6 and 6.1 milliseconds. A round ran the settings one after the other, so compare them within a round. The tables have the middle of the rounds.

The energy is what macOS counts for the game's process, which `proc_pid_rusage` gives.
