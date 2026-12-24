# Performance

How to find what's slow in a game, make it faster, and check that it helped. The times are with Zero C#, which games are published with, on a Mac with an Apple M4.

## Finding what's slow

1. **Record the game while it's slow,** with [`--record-input`](../02-making-a-game/02-input.md#recording-and-replaying), so that each run does the same.
2. **Find the slow block,** with the [profiler](../02-making-a-game/15-profiler.md).
3. **Find the slow functions in it.** On a Mac, Xcode's Instruments shows them. Run this from the repository's root, where `ZeroStripSymbols=false` keeps their names in the build:

   ```bash
   dotnet build src/cs/games/PlanetOS -c Release -p:IsZeroCSharp=true -p:ZeroStripSymbols=false
   xcrun xctrace record --template 'CPU Counters' --output planet.trace --launch -- artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS --no-window --replay-input recording.txt
   open planet.trace
   ```

Instruments also shows what the CPU loses time to:

- **Instruction Processing Bottleneck:** it waits for results, so [break up chains](#breaking-up-chains), or for memory, so change [how the data is laid out](../03-working-on-dna/02-handbook.md#design).
- **Discarded Bottleneck:** it guessed wrong and threw work away, so [don't make it guess](#not-making-the-cpu-guess). Instruction Delivery Bottleneck is then high too.

The function that waits isn't always the slow one. `Maths.Exp` had 11% of planetOS's cycles, but a faster one took away 39%, because the function that calls it had waited for its result.

## Making it faster

Start with code that runs for every item. At its fastest, planetOS steps a [cell](../03-working-on-dna/05-planetos.md#performance-budgets) over 400,000 times in a frame, so a nanosecond less for each is 0.4 milliseconds less work. These ideas can make code harder to read, so use them only where they're measured to help:

| Idea | The example, in nanoseconds for each item | planetOS's CPU cycles | planetOS's steps |
|---|---|---|---|
| [Breaking up chains](#breaking-up-chains) | 0.57 → 0.16 | 39% fewer | 27% shorter |
| [Not making the CPU guess](#not-making-the-cpu-guess) | 3.1 → 0.6 | 4% fewer | 5% shorter |
| [Reading a value once](#reading-a-value-once) | – | 5% fewer | No shorter |
| [Keeping rare code apart](#keeping-rare-code-apart) | 1.9 → 0.9 | – | – |
| [Counting in a local](#counting-in-a-local) | 2.2 → 0.6 | – | – |

Each of planetOS's is on top of the ones above it. Savings don't add up: on its own, the second took away 7% of the cycles, and made the steps 9% shorter.

### Breaking up chains

The CPU works on several calculations at once, but one that needs another's result waits for it. In this loop, each addition waits for the one before:

```csharp
var total = 0f;
foreach (var amount in amounts)
{
    total += amount;
}
```

Four totals don't wait for each other:

```csharp
var first = 0f;
var second = 0f;
var third = 0f;
var fourth = 0f;
var i = 0;
for (; i + 3 < amounts.Length; i += 4)
{
    first += amounts[i];
    second += amounts[i + 1];
    third += amounts[i + 2];
    fourth += amounts[i + 3];
}

for (; i < amounts.Length; i++)
{
    first += amounts[i];
}

var total = first + second + third + fourth;
```

- **Take divisions out of a chain first,** and multiply by a number that's divided once. A series of 14 terms, as `Maths.Exp` has, takes 10.5 nanoseconds with divisions and 1.9 with multiplications.
- **The last bits can change,** because floats that are added in another order round differently. They're still the same on every computer, but an older recording may not replay.

### Not making the CPU guess

The CPU guesses which way a branch goes, and a wrong guess throws work away. [`Maths.MaxBranchless`](../02-making-a-game/04-maths.md) has no branch:

```csharp
var rain = Maths.MaxBranchless(moisture - rainStarts, 0) * RainedPerStep;
```

- **Use it where the CPU can't guess,** such as whether it rains in a cell, which it got wrong in 4 of 10 cells.
- **Keep `Math.Max` where it can,** such as for the largest of many values, which rarely changes. With a right guess the CPU doesn't wait for the comparison, so `MaxBranchless` takes twice as long there.
- **A branch that it guesses right costs little.** planetOS's cells have four more such comparisons, and gained nothing without their branches.
- **To find the ones that it guesses wrong,** take out one branch at a time, and [measure](#checking-that-it-helped).

### Reading a value once

When two calculations need the same value, read it once and give it to both. planetOS's cells do that with the moisture of their four neighbors, which both the wind and the spreading need.

When a loop would look up a value that never changes, keep it next to each item. An entity table's columns keep their component and its size, so adding a tag to an entity with three components and taking it away takes about 120 nanoseconds, not 175.

### Keeping rare code apart

With Zero C#, a function clears the memory for all that it may need each time it's called, also for a log message that it almost never writes. So give the message a function of its own:

```csharp
private static float Grow(float plant)
{
    if (plant > LargestPlant)
    {
        LogTooLarge(plant);
    }

    return (plant * GrowthPerStep) + 1;
}

private static void LogTooLarge(float plant)
{
    Log.Warning("A plant of {0} is too large"u8, plant);
}
```

Zero C# also inlines few functions: see [CODE-12](../03-working-on-dna/02-handbook.md#code). So check first whether there's anything to do, and only then call the function. That's why adding to an array with room takes 1.4 nanoseconds, not 4.2.

### Counting in a local

When a loop changes a field for every item, such as a count or a total, the CPU writes it to memory and reads it back for the next item. Change a local instead, and write the field once, after the loop:

```csharp
var energy = herd.Energy;
foreach (ref readonly var animal in animals)
{
    energy += animal.Energy;
}

herd.Energy = energy;
```

An array's count is such a field, and [an adder](../02-making-a-game/05-collections.md#adding-many-items) keeps it in a local.

## Checking that it helped

1. **Replay the recording.** If the game [adds its state](../02-making-a-game/02-input.md#checking-that-a-replay-plays-the-same), the replay stops at the first frame that's different. If you meant to change it, take the `State` lines out of a copy, and replay that.
2. **Compare the branch with `main`:**

   ```bash
   dotnet src/cs/scripts/MeasureGame.cs games/PlanetOS recording.txt --main
   ```

   The game's folder is relative to `src/cs`. The script replays the recording with both builds, in turns, and writes how much of the frame each block with a [budget](../02-making-a-game/15-profiler.md#budgets) took.
3. **Count the CPU's cycles,** on a Mac:

   ```bash
   /usr/bin/time -l taskpolicy -a artifacts/zero-cs/bin/Games.PlanetOS/release/Games.PlanetOS --no-window --replay-input recording.txt
   ```

- **Cycles are work, not time,** so look at both.
- **Cycles differ less between runs of the same build:** by up to 5%, where the time differed by up to 20%. To see a smaller change, run both builds in turns, several times.
- **Time one change at a time,** and take out what doesn't help.
- **Let a Mac rest first,** as [TEST-7 to TEST-9](../03-working-on-dna/02-handbook.md#testing) say.
