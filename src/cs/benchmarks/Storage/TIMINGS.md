# Timing the arrays

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

| Version | Commit | What it is |
|---|---|---|
| `main` | `ecfed16b` | Where #392 starts from: a full `ArrayDynamic` moves its items to a larger block |
| #392 | `9250a0b6` | Each `ArrayDynamic` reserves 2 GB of addresses and gets memory as it grows, so its items never move |
| #392 with the cure | `249bc8e8` | A trial that isn't in #392 yet: see [the cure](#the-cure) |
| The cure, 640 bytes only | `da8cdcd1` | The same without step 2, to see how much that one does |

The columns with "no checks" are builds without DNA's [checks](../../../../docs/02-making-a-game/07-logging.md#checks). Games usually keep them, so look at the other columns first.

## What's wrong with #392

Its first timings missed two things. Both were seen on a Mac with an Apple M4, and nothing here was ever timed on Windows.

**Many arrays push each other out of the L1 cache:**

- A CPU decides by an address' last 12 to 14 bits where it keeps the memory in L1. It has room for only 8 to 12 pieces that agree in those bits.
- In #392, every array starts at the same place in its page. So when a loop uses more arrays than fit, each read throws out what another array needs next.
- On a Mac, large blocks from the C library do the same: those of an `ArrayBounded`, of an entity table's columns, and on `main` of a large `ArrayDynamic`.

**Every array takes at least 64 KB.** So about 1,000 arrays of one item fill the default budget of 64 MB, and the game ends.

### The cure

1. Each array starts 640 bytes further on in its page than the one before, and its first item is at the start of a cache line.
2. Each array also starts one page further on, inside its 2 GB. That's probably for the TLB, a CPU's small table of page addresses, which has places like L1's.
3. An array gets one page of memory at first, not 64 KB.
4. Each large block of the allocator starts 640 bytes further on too. That would be a pull request of its own.

## Running it

You need Git, a clone with the whole history, the .NET SDK that `global.json` names, the internet, and a CPU with AVX2. Zero C# comes from NuGet. You don't need Slang or the Vulkan SDK.

1. **On Windows, make a short folder** such as `C:\t`, and set the variable `TMP` to it, as in `$env:TMP = 'C:\t'`. What the script builds has paths of up to 235 characters in there, and Windows may allow only 260 in all.
2. **Check that the variable `CI` isn't set.** With it, a warning stops the build.
3. **Close other programs,** and plug a laptop in.
4. **From the repository's root, run this.** Claude should do that in the background, because it takes longer than a command may:

   ```bash
   dotnet src/cs/scripts/TimeArrays.cs
   ```

It builds the four versions in temporary work trees with Zero C#, and times them in turns. On a cool Mac, that takes about 15 minutes. The tables are in `artifacts/array-timings.md` too, until the next run replaces them.

| To time | Run |
|---|---|
| Everything quickly, to see whether it works | `dotnet src/cs/scripts/TimeArrays.cs 1` |
| Only the arrays and entities | `dotnet src/cs/scripts/TimeArrays.cs arrays` |
| Only the games | `dotnet src/cs/scripts/TimeArrays.cs games` |
| With 10 layouts of the code, not 5 | `dotnet src/cs/scripts/TimeArrays.cs 10` |

- **It has never run on Windows.** CI ran #392's tests and both games there, but never this script or the cure. The benchmark was only built for Windows, on a Mac.
- **If something fails, look for `FAILED` in what it wrote.** The end of that step's log is below it.
- **If your user folder's name has a space,** set `NUGET_PACKAGES` to a folder without one. Zero C#'s linker may not find a file in a path with a space.
- **It can be silent for 5 minutes,** while a hot computer cools down.
- **If you stop it,** delete its `dna-` folder in the temporary folder, and run `git worktree prune`.
- `Program.cs` runs one case by its number, or all of them without one. The cases are in `TrialCases*.cs`, and `main` can't build the ones in files with `New` in their name.

## What only Windows can answer

These CPUs have other caches and other pages than a Mac, so these are guesses until a computer with an Intel or an AMD CPU has run them:

| Question | Compare |
|---|---|
| Are a few arrays enough to be slow in #392, on AMD? | "a random one of 2 arrays", "6 `ArrayDynamic`s" and "Read one `ArrayDynamic` and write the next": #392's column against the cure's |
| How much does step 2 of the cure do there? | The cure's column against "The cure, 640 bytes only" |
| Are 128 bytes between arrays enough, or must it be 640? | #392 in the two rows with "from 128 bytes further on", against "The cure, 640 bytes only" in the same rows without it |
| How dear is a new page? | #392's "`Add` while it grows" against its "`Add` with room, 1,000,000 items, once" |
| Do large blocks need the cure there too? | "12 `ArrayBounded`s of 300,000 numbers" and "12 columns": `main`'s column against the cure's |

- **A few arrays on AMD:** its L1 finds memory by a hash of address bits 12 to 27, says [a paper](https://misc0110.net/files/takeaway.pdf) (section 3.2). Arrays 2 GB apart agree in these, so two would throw each other out. On Zen 5, whose hash [has more bits](https://doi.org/10.3929/ethz-c-000809158), it may take three.
- **128 or 640 bytes:** a read may have to wait for an earlier write to the same place in another page, which is called 4K aliasing.
- **New pages:** they're 4 KB on Windows and 16 KB on a Mac, so a growing array asks for four times as many. 256 of the items fill one.
- **Large blocks:** Windows' heap probably puts blocks of less than 1 MB next to each other, and gives larger ones pages of their own. So the row with 300,000 numbers says the most.
- **512 arrays:** the cure has 64 starts in a Mac's page, but only 16 in one of 4 KB. So it may help less in these rows.

## On a Mac

A MacBook Air (Apple M4, macOS 27.2). These numbers show which differences to expect, not how large they are elsewhere.

### Many arrays, and where they start

**These are rough:** one layout of the code, on a warm Mac while other programs ran. So they're higher than on a cool Mac, and can't be compared with the tables below.

| Nanoseconds | `main` | #392 | #392 with the cure | The cure, 640 bytes only |
|---|---|---|---|---|
| Read the first item of a random one of 2 arrays | 1.28 | 1.12 | 1.13 | 1.13 |
| `Add` to a random one of 32 arrays | 4.12 | 8.82 | 2.98 | 3.99 |
| Read the first item of a random one of 32 arrays | 1.28 | 3.67 | 1.13 | 2.16 |
| `Add` to a random one of 512 arrays | 4.79 | 10.96 | 4.58 | 7.82 |
| Read the first item of a random one of 512 arrays | 1.06 | 6.15 | 1.52 | 5.27 |
| 6 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.38 | 0.49 | 0.24 | 0.29 |
| 12 `ArrayDynamic`s of 10,000 numbers in step, each number | 2.79 | 3.07 | 0.35 | 0.53 |
| Read one `ArrayDynamic` and write the next, 1,000 items | 0.44 | 0.44 | 0.44 | 0.44 |
| 6 `ArrayBounded`s of 10,000 numbers in step, each number | 0.34 | 0.35 | 0.27 | – |
| 12 `ArrayBounded`s of 10,000 numbers in step, each number | 3.15 | 3.40 | 0.41 | – |
| 12 `ArrayBounded`s of 300,000 numbers in step, each number | 3.05 | 3.33 | 0.52 | – |
| 12 columns of 10,000 entities in step, each number | 2.82 | 3.10 | 0.37 | – |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 2.21 | 2.03 | 1.23 | – |

- **Steps 1 and 2 of the cure both help.** Three more runs of the rows with an `ArrayDynamic` gave the same order each time.
- **Two arrays, or a copy from one to the next, make no difference here.** On AMD they may.

### `main` and #392

From a cool Mac, before the cure and its cases were there. Each number is the middle of five layouts of the code, with the lowest and the highest:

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

- **Where the code lies changes the time,** even when the code is the same. On the Mac, reading by index on `main` takes from 0.51 to 1.00 ns. So the script builds each version five times, with the same random padding between the functions of all of them.
- **A difference counts only if it's larger than the ranges** behind the numbers. They're the lowest and the highest of the five layouts.
- **On a CPU with fast and slow cores,** Windows chooses which ones run the programs, and the script only gives them a high priority. To keep them on fast ones, start it with `start /affinity`: its programs inherit that.
- **Compare a computer with itself,** one version with another.
