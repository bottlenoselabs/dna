# planetOS

planetOS is the game in `src/cs/games/PlanetOS`: a miniature planet whose air, climate, plants and animals keep each other going. It shows what DNA needs next, as the [roadmap](../01-start-here/02-roadmap.md) says, and it's where DNA is measured in a game. Players get it from [itch.io](https://bottlenoselabs.itch.io/planetos).

## Performance goals

planetOS holds 60 frames a second at its fastest speed: 256 times real time, which the [in-game editor](../02-making-a-game/13-in-game-editor.md)'s Time section goes up to. A frame then has 17 or 18 of the planet's steps, and at most one of its days.

Each goal is the longest that a block of planetOS's code may take in one frame. Together they take 15 milliseconds of a frame's 16.7:

| Block | Goal, in milliseconds | What it is |
|---|---|---|
| `Steps` | 12 | All of a frame's steps |
| `Air, climate and plants` | 9 | The wait for 18 steps of the 24,576 cells: 0.5 milliseconds a step |
| `Planet` | 3 | A day of the planet's world: the animals, 5,000 grazers and 400 hunters, the most the planet has in its first 30 years, then the day's measuring and wind |
| `Eating` | 0.8 | The grazers eat |
| `Hunting` | 0.5 | The hunters follow the herds, catch grazers, have young and starve |
| `Fates` | 0.3 | The grazers' young are born |
| `Counting` | 0.6 | The grazers and their herds are counted |
| `Measuring` | 0.3 | The day's averages of the cells |
| `Blowing` | 0.5 | The day's wind, from the day's temperatures |
| `State hash` | 1 | The cells are added to the frame's [state hash](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), while input is recorded or replayed |
| `Ui` | 1 | The windows |
| `Picture` | 1 | The planet is drawn |

- `Steps` has the two blocks under it, which take all of it.
- `Planet` is the planet's [world](../02-making-a-game/12-entities.md), and the six after it are its systems, which take all of it.

The cells' [jobs](../02-making-a-game/11-jobs.md) have goals too, for how much of the threads' time their batches may take in a frame. On 8 threads, the 9 milliseconds of the cells' steps are 72 milliseconds of the threads' time, and the three jobs get 69 of them:

| Job | Goal, in milliseconds |
|---|---|
| `AirStep` | 40 |
| `ClimateCellsStep` | 25 |
| `PlantsStep` | 4 |

`Goals.cs` gives them to the [profiler](../02-making-a-game/15-profiler.md#goals) before the first frame, in a game built with it.

## Measuring it

Build planetOS with Zero C#, and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/PlanetOS -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS
```

Then:

1. Open the editor with F1.
2. In Time, choose 256× as the Speed.
3. In Performance, press Start.
4. Leave it for 30 of the planet's years, which is 25,300 frames, or 7 minutes at 60 frames a second.

The `over` column then says in how many frames each block and job took longer than its goal, out of the frames counted beside the Stop button.

## What it measured

These times are from before the day's measuring and wind were systems. `Measure` is today's `Measuring`. `Planet` had the animals' four systems and a goal of 2.5 milliseconds, `Hunting`'s goal was 0.8, and the wind, today's `Blowing`, wasn't timed.

With Zero C#, on a MacBook Air with an Apple M4, which has no fan, without a window, started with `taskpolicy -a`, as [TEST-7](02-handbook.md#testing) says, in 25,469 frames, which is 30 of the planet's years. The Mac had rested for 17 minutes, as [TEST-9](02-handbook.md#testing) says, and other programs used less than one of its ten cores. The times are in milliseconds:

| Block or job | Goal | The slowest of 240 frames, usually | Frames over the goal |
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

A frame took 5.5 milliseconds on average, and the slowest took 19.

- **`Hunting`, `Fates` and `Counting` are within their goals in every frame,** in two runs of the same 30 years, the second started 7 seconds after the first ended. In the slowest frame of 240, `Counting` usually takes 0.14 to 0.17 milliseconds, and it took up to 0.30. `Fates` usually takes 0.04 to 0.05, and took up to 0.11. `Hunting` usually takes 0.10 to 0.13, and took up to 0.27.
- **The Mac slows as it warms.** The planet does the same work in every run. In the first run, macOS's thermal level went from 0 to 1 after a minute and a half, and to 2 twenty seconds later: a frame took 5.4 milliseconds before and 5.7 after. The second run was at level 2 from its start, and a frame took 6.0 milliseconds, on 12 watts where the first had 17. The table has the first run. The jobs' goals are for the threads' time, which is longer when the Mac is slower: `AirStep` was over its goal in 0 and 2 frames, and `ClimateCellsStep` in 1 and 1.
- **A Mac that has worked for hours is slower still.** Half an hour before, after hours of builds and tests, two runs one after the other took 6.7 and 8.2 milliseconds a frame, the second on 5 watts. `Air, climate and plants` was over its goal in 954 and 530 frames, `Steps` in 119 and 64, `AirStep` in 3,865 and 3,310, and `ClimateCellsStep` in 861 and 525. Their thermal level wasn't read.
- **Other programs make the cells' steps go over, and so does a warm Mac.** In the two runs, `Air, climate and plants` was over its goal in 11 and 30 frames, and `Steps` in 3 and 6. In an older run beside two busy programs, where a frame took 8.8 milliseconds on average, they were over in 2,132 and 369 frames.
- **`Eating` and `Measure`, which wait for a job, went over too:** `Eating` in 9 and 5 frames, and `Measure` in 3 and 4, and they took up to 1.5 milliseconds. A thread that waits more than 50 microseconds for the jobs' lock sleeps for a millisecond, which it did about 2,400 times in the first run and 3,100 in the second.
- **The state hash** isn't made without a recording or a replay. In the replays it took up to 0.8 milliseconds.

## Workers and cores

planetOS's [workers](../02-making-a-game/11-jobs.md#workers) run on all of the CPU's cores, at the priority of the game's own thread. On a Mac with an Apple M4, which has 4 performance cores and 6 efficiency cores, that's 9 workers, and the game's own thread is the tenth that runs a frame's work: a thread for each core. Fewer workers were slower and took more energy, a lower class for them wasn't faster, and one worker more or fewer made little difference.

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
