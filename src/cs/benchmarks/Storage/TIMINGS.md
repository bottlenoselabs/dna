# Timing the arrays

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

- **Before** is `ecfed16b`, the commit of `main` that #392 starts from.
- **After** is `9250a0b6`, #392's commit. This branch adds only the timing to it.

## Running it

Close other programs, plug a laptop in, and run this from the repository's root:

```bash
dotnet src/cs/scripts/TimeArrays.cs
```

It builds both versions with Zero C#, with and without checks, and times them in turns. On the Mac below, that takes about six minutes. The tables are in `artifacts/array-timings.md` too.

| To time | Run |
|---|---|
| Only the arrays and entities | `dotnet src/cs/scripts/TimeArrays.cs arrays` |
| Only the games | `dotnet src/cs/scripts/TimeArrays.cs games` |
| With 10 rounds, not 5 | `dotnet src/cs/scripts/TimeArrays.cs 10` |

`Program.cs` runs one case by its number, or all of them without one. The cases are in `TrialCases.cs`, and the ones that `main` can't build are in the files with `New` in their name.

## On a Mac

A MacBook Air (Apple M4) that was cool. Each is the middle of six random orders of the program's functions, in nanoseconds unless it says otherwise:

| | `main` | #392 | `main`, no checks | #392, no checks |
|---|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 540 µs | 8.7 µs | 492 µs | 10.7 µs |
| `Add` while it grows to 1,000,000 items | 2.84 | 1.92 | 2.56 | 1.88 |
| `Add` with room, 1,000 items | 1.01 | 0.80 | 0.53 | 0.94 |
| `Add` with room, 1,000,000 items, once | 1.23 | 1.46 | 1.45 | 1.42 |
| `Add` with room, 1,000,000 items, ten times | 1.12 | 1.46 | 1.45 | 1.39 |
| Make an array, add 16 items and destroy it | 487 | 82.5 | 294 | 45.5 |
| Read by index, 1,000 items | 0.77 | 0.77 | 0.53 | 0.52 |
| Read by span, 1,000 items | 0.28 | 0.27 | 0.27 | 0.27 |
| Read a new array of 1,000,000 items in a random order, once | 1.51 | 2.88 | 1.46 | 2.78 |
| The same, ten times | 1.16 | 1.35 | – | – |
| Get a component of one of 10,000 entities | 9.05 | 8.70 | 6.93 | 6.69 |
| Get a component of one of 100,000 entities | 8.95 | 8.94 | – | – |
| Make an entity | 97.6 | 92.9 | – | – |
| Destroy an entity | 32.2 | 31.4 | – | – |
| Replace an entity, one of 100,000 | 125 | 126 | – | – |
| Add and remove a tag | 119 | 121 | – | – |
| Loop over entities | 0.64 | 0.65 | – | – |
| The longest pause while making 100,000 entities | 192 µs | 199 µs | – | – |
| Add with an adder, 1,000 items | – | 0.52 | – | 0.41 |
| Add with an adder, 1,000,000 items | – | 0.47 | – | 0.47 |
| `AddMany`, 1,000 items | – | 0.46 | – | 0.45 |
| `AddMany`, 1,000,000 items | – | 0.38 | – | 0.38 |
| Make an array on a shared stack, add 16 items and destroy it | – | 27.1 | – | 15.7 |
| The same with an adder | – | 17.3 | – | 16.0 |
| `Add` with room, above an array of 400 KB, 1,000 items | – | 1.13 | – | – |
| Read by index there | – | 0.76 | – | – |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | – | 1.18 | – | – |
| `Add` with room there, 1,000,000 items | – | 1.43 | – | – |

Both games took as many CPU cycles as on `main`: 17.25 billion, not 17.27, in arenaOS, and 33.54 billion in planetOS, on both.

## Reading the numbers

- **The script has never run on Windows.** CI ran #392's tests and both games there, but not this. If it fails, its last lines name the log.
- **It has one order of the functions,** not six. In a loop that takes less than 2 ns for each item, where the code lies can change a number a lot: on the Mac, reading by index on `main` took from 0.53 to 1.00 ns.
- **On a CPU with fast and slow cores,** check that the programs ran on fast ones. The script only gives them a high priority.
- **Compare a computer with itself,** `main` with #392. The Mac's numbers show which differences to expect, not how large they are elsewhere.

These are the most likely to differ on Windows:

- **An array that grows,** and the first reads of a new one. A new page of memory is 4 KB there, and 16 KB on a Mac, so there are four times as many to ask for.
- **Making and destroying a large array.** #392 gives its memory back when it's destroyed, except for the first 64 KB.
