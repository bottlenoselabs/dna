# Timing the arrays

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

- **Before** is `ecfed16b`, the commit of `main` that #392 starts from.
- **After** is `9250a0b6`, #392's commit.

## Running it

Close other programs, plug a laptop in, and run this from the repository's root:

```bash
dotnet src/cs/scripts/TimeArrays.cs
```

It builds both versions in temporary work trees with Zero C#, with and without checks, and times them in turns. On the Mac below, that takes about 7 minutes. The tables are in `artifacts/array-timings.md` too.

| To time | Run |
|---|---|
| Only the arrays and entities | `dotnet src/cs/scripts/TimeArrays.cs arrays` |
| Only the games | `dotnet src/cs/scripts/TimeArrays.cs games` |
| With 10 layouts of the code, not 5 | `dotnet src/cs/scripts/TimeArrays.cs 10` |

`Program.cs` runs one case by its number, or all of them without one. The cases are in `TrialCases.cs`, and the ones that `main` can't build are in the files with `New` in their name.

## On a Mac

A MacBook Air (Apple M4, macOS 27.2) that was cool. This is what the script wrote. Each number is the middle of the five layouts, with the lowest and the highest:

| Nanoseconds, or as it says | `main` | #392 | `main`, no checks | #392, no checks |
|---|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 590.58 µs (543.58–609.46) | 11.58 µs (10.29–12.58) | 496.13 µs (489.67–505.33) | 9.29 µs (7.38–10.83) |
| `Add` while it grows to 1,000,000 items | 2.88 (2.76–2.93) | 2.02 (2.00–2.02) | 2.78 (2.70–2.79) | 2.07 (2.00–2.07) |
| `Add` with room, 1,000 items | 1.00 (1.00–1.25) | 0.79 (0.75–0.96) | 0.51 (0.51–0.51) | 0.86 (0.79–0.89) |
| `Add` with room, 1,000,000 items, once | 1.35 (1.12–1.36) | 1.49 (1.49–1.52) | 1.49 (1.49–1.49) | 1.52 (1.49–1.53) |
| `Add` with room, 1,000,000 items, ten times | 1.13 (1.12–1.38) | 1.49 (1.49–1.49) | 1.49 (1.49–1.49) | 1.49 (1.49–1.49) |
| Make an array, add 16 items and destroy it | 485.40 (472.12–502.13) | 76.16 (73.80–76.89) | 291.33 (284.76–306.05) | 41.84 (41.33–43.65) |
| Read by index, 1,000 items | 0.98 (0.51–1.00) | 0.75 (0.75–0.75) | 0.51 (0.50–0.53) | 0.50 (0.50–0.51) |
| Read by span, 1,000 items | 0.26 (0.26–0.26) | 0.26 (0.26–0.26) | 0.26 (0.26–0.26) | 0.26 (0.26–0.26) |
| Read a new array of 1,000,000 items in a random order, once | 1.62 (1.57–1.71) | 3.10 (3.00–3.22) | 1.55 (1.54–1.61) | 2.91 (2.88–2.98) |
| The same, ten times | 1.18 (1.16–1.30) | 1.42 (1.39–1.56) | 1.13 (1.09–1.28) | 1.29 (1.26–1.38) |
| Get a component of one of 10,000 entities | 9.18 (8.74–9.91) | 9.37 (8.69–9.60) | 7.88 (6.94–8.69) | 7.65 (6.69–7.88) |
| Get a component of one of 100,000 entities | 9.24 (8.98–10.12) | 9.77 (8.85–9.86) | 7.94 (7.03–8.88) | 7.77 (6.84–8.00) |
| Make an entity | 98.60 (96.65–100.16) | 93.46 (91.46–93.85) | 87.16 (85.54–88.32) | 81.96 (80.74–84.28) |
| Destroy an entity | 33.36 (31.71–33.57) | 33.50 (31.70–35.93) | 29.15 (28.59–30.36) | 29.57 (28.86–29.87) |
| Replace an entity, one of 100,000 | 124.81 (123.81–128.23) | 128.83 (123.04–131.71) | 111.68 (108.32–113.03) | 114.53 (111.98–117.83) |
| Add and remove a tag | 122.49 (116.32–124.85) | 123.37 (115.61–123.89) | 108.83 (107.55–111.89) | 111.30 (107.98–112.33) |
| Loop over entities | 0.65 (0.64–0.66) | 0.65 (0.65–0.65) | 0.64 (0.64–0.66) | 0.64 (0.64–0.65) |
| The longest pause while making 100,000 entities | 199.58 µs (192.04–205.96) | 217.08 µs (208.33–230.67) | 181.58 µs (164.04–216.00) | 207.08 µs (201.67–243.46) |
| Add with an adder, 1,000 items | – | 0.50 (0.28–0.51) | – | 0.50 (0.28–0.51) |
| Add with an adder, 1,000,000 items | – | 0.50 (0.50–0.50) | – | 0.50 (0.50–0.50) |
| `AddMany`, 1,000 items | – | 0.44 (0.43–0.45) | – | 0.44 (0.43–0.45) |
| `AddMany`, 1,000,000 items | – | 0.39 (0.39–0.40) | – | 0.39 (0.39–0.39) |
| Make an array on a shared stack, add 16 items and destroy it | – | 28.35 (25.01–31.78) | – | 14.35 (14.10–14.85) |
| The same with an adder | – | 17.29 (13.90–18.06) | – | 14.84 (11.39–14.85) |
| `Add` with room, above an array of 400 KB, 1,000 items | – | 1.14 (1.13–1.14) | – | 1.22 (1.09–1.24) |
| Read by index there | – | 0.75 (0.75–0.76) | – | 0.50 (0.50–0.51) |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | – | 1.43 (1.28–1.78) | – | 1.28 (1.13–1.68) |
| `Add` with room there, 1,000,000 items | – | 1.49 (1.49–1.53) | – | 1.49 (1.49–1.50) |

The games are the middle of five runs, with the shortest and the longest:

| Seconds to replay | `main` | #392 |
|---|---|---|
| ArenaOS | 4.16 (3.93–4.36) | 4.03 (3.95–4.22) |
| PlanetOS | 2.21 (2.11–2.38) | 2.17 (2.11–2.37) |

Counted in CPU cycles, both games take as long as on `main`: 17.25 billion, not 17.27, in arenaOS, and 33.54 billion in planetOS, on both.

## Reading the numbers

- **The script has never run on Windows.** CI ran #392's tests and both games there, but not this. If it fails, its last lines name the log.
- **Where the code lies changes the time,** even when the code is the same. On the Mac, reading by index on `main` took from 0.51 to 1.00 ns. So the script builds each version five times, with the same random padding between the functions of both.
- **A difference counts only if it's larger than the ranges** behind the numbers. They're the lowest and the highest of the five layouts.
- **On a CPU with fast and slow cores,** check that the programs ran on fast ones. The script only gives them a high priority.
- **Compare a computer with itself,** `main` with #392. The Mac's numbers show which differences to expect, not how large they are elsewhere.

These are the most likely to differ on Windows:

- **An array that grows,** and the first reads of a new one. A new page of memory is 4 KB there, and 16 KB on a Mac, so there are four times as many to ask for.
- **Making and destroying a large array.** #392 gives its memory back when it's destroyed, except for the first 64 KB.
