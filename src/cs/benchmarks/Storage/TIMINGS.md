# Timing the arrays

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

| Version | Commit | What it is |
|---|---|---|
| `main` | `ecfed16b` | Where #392 starts from: a full `ArrayDynamic` moves its items to a larger block |
| #392 | `9250a0b6` | As it was at first: each `ArrayDynamic` reserves 2 GB of addresses and gets memory as it grows, so its items never move |
| #392 with the cure | `dfcf6db1` | Steps 1 to 5 of [the cure](#the-cure). #392 has steps 1 to 4 now, which are all that change an `ArrayDynamic` |
| The cure, 640 bytes only | `1e8400d4` | The same without step 2, to see how much that one does |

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
2. Each array also starts one page further on, inside its 2 GB. That's for the TLB, a CPU's small table of page addresses, which has places like L1's: see [why](#why).
3. After 89 arrays, both start over. That's a prime number, so of 32 arrays that are 8, 16 or 64 apart, as when a game goes over the same array of many things, at most 6 start at the same place in their page. L1 has room for those.
4. An array gets one page of memory at first, then as much again each time, but 1 MB at most. A destroyed one keeps up to 64 KB for the next, and only what the next one can use counts for the budget.
5. Each large block of the allocator starts 640 bytes further on too. That would be a pull request of its own.

## Running it

You need Git, a clone with the whole history, the .NET SDK that `global.json` names, the internet, and a CPU with AVX2. Zero C# comes from NuGet. You don't need Slang or the Vulkan SDK.

1. **On Windows, make a short folder** such as `C:\t`, and set the variable `TMP` to it in the same command as step 4. What the script builds has paths of up to 235 characters in there, and Windows may allow only 260 in all.
   - PowerShell: `$env:TMP = 'C:\t'; dotnet src/cs/scripts/TimeArrays.cs`
   - Git Bash: `TMP='C:\t' dotnet src/cs/scripts/TimeArrays.cs`
   - The line "The logs are in" shows which folder it uses.
2. **Check that the variable `CI` isn't set.** With it, a warning stops the build.
3. **Close other programs,** and plug a laptop in.
4. **From the repository's root, run this.** Claude should do that in the background, because it takes longer than a command may:

   ```bash
   dotnet src/cs/scripts/TimeArrays.cs
   ```

It builds the four versions in temporary work trees with Zero C#, and times them in turns. On a Mac, that takes 15 to 30 minutes. The tables are in `artifacts/array-timings.md` too, until the next run replaces them.

| To time | Run |
|---|---|
| Everything quickly, to see whether it works | `dotnet src/cs/scripts/TimeArrays.cs 1` |
| Only the arrays and entities | `dotnet src/cs/scripts/TimeArrays.cs arrays` |
| Only the games | `dotnet src/cs/scripts/TimeArrays.cs games` |
| With 10 layouts of the code, not 5 | `dotnet src/cs/scripts/TimeArrays.cs 10` |

- **If you timed an older version of this branch,** pull it and run it again. Tables without a row "32 of the 512" are from an older cure.
- **It has never run on Windows.** CI ran #392's tests and both games there, with steps 1 to 4 too, but never this script. The benchmark was only built for Windows, on a Mac.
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
| Does step 3 hold with pages of 4 KB? | The cure's column in the rows with "32 of the 512" and "those 32", against "a random one of 32 arrays": it holds if they take as long |
| How dear is a new page? | #392's "`Add` while it grows" against its "`Add` with room, 1,000,000 items, once" |
| Do large blocks need the cure there too? | "12 `ArrayBounded`s of 300,000 numbers" and "12 columns": `main`'s column against the cure's |

- **A few arrays on AMD:** its L1 finds memory by a hash of address bits 12 to 27, says [a paper](https://misc0110.net/files/takeaway.pdf) (section 3.2). Arrays 2 GB apart agree in these, so two would throw each other out. On Zen 5, whose hash [has more bits](https://doi.org/10.3929/ethz-c-000809158), it may take three.
- **Step 2 on AMD:** it changes bits of that hash too, so there a difference can come from L1, not only from the TLB.
- **128 or 640 bytes:** a read may have to wait for an earlier write to the same place in another page, which is called 4K aliasing.
- **New pages:** they're 4 KB on Windows and 16 KB on a Mac, so a growing array asks for four times as many. 256 of the items fill one.
- **Large blocks:** Windows' heap probably puts blocks of less than 1 MB next to each other, and gives larger ones pages of their own. So the row with 300,000 numbers says the most.
- **512 arrays:** the cure has 64 starts in a Mac's page, but only 16 in one of 4 KB. So it may help less in these rows.
- **32 of the 512:** each is 16 arrays after the one before, so with 4 KB pages and 128 places instead of 89, all 32 would start at the same place.

## On a Mac

A MacBook Air (Apple M4, macOS 27.2) that was cool and did nothing else. These numbers show which differences to expect, not how large they are elsewhere.

Each number is the middle of five layouts of the code, each the better of two runs, with the lowest and the highest.

### Many arrays, and where they start

| Nanoseconds | `main` | #392 | #392 with the cure | The cure, 640 bytes only |
|---|---|---|---|---|
| Read the first item of a random one of 2 arrays | 0.58 (0.58–0.74) | 0.65 (0.65–0.65) | 0.65 (0.65–0.65) | 0.65 (0.65–0.65) |
| `Add` to a random one of 32 arrays | 2.25 (2.19–2.36) | 4.56 (4.52–4.79) | 1.71 (1.71–1.72) | 2.24 (2.21–2.25) |
| Read the first item of a random one of 32 arrays | 0.74 (0.74–0.74) | 2.11 (2.08–2.81) | 0.66 (0.65–0.66) | 1.12 (1.11–1.20) |
| `Add` to a random one of 512 arrays | 2.49 (2.48–2.54) | 5.96 (5.70–6.08) | 2.33 (2.33–2.36) | 4.47 (3.88–4.50) |
| Read the first item of a random one of 512 arrays | 0.74 (0.74–0.74) | 3.37 (3.17–3.39) | 0.93 (0.93–0.94) | 3.15 (2.94–3.77) |
| `Add` to a random one of 32 of the 512, each 16 after the one before | 2.33 (2.16–2.35) | 4.76 (4.75–5.14) | 1.72 (1.71–1.73) | 2.28 (2.27–2.35) |
| Read the first item of a random one of those 32 | 0.74 (0.63–0.74) | 2.27 (2.25–2.29) | 0.66 (0.66–0.67) | 1.14 (1.12–1.21) |
| 6 `ArrayBounded`s of 10,000 numbers in step, each number | 0.20 (0.19–0.20) | 0.20 (0.19–0.20) | 0.15 (0.15–0.16) | – |
| 12 `ArrayBounded`s of 10,000 numbers in step, each number | 1.73 (1.64–1.77) | 1.75 (1.74–1.83) | 0.24 (0.24–0.24) | – |
| 12 `ArrayBounded`s of 300,000 numbers in step, each number | 1.74 (1.69–1.75) | 1.74 (1.71–1.75) | 0.27 (0.27–0.28) | – |
| 6 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.21 (0.21–0.22) | 0.32 (0.28–0.32) | 0.15 (0.15–0.15) | 0.18 (0.18–0.19) |
| 12 `ArrayDynamic`s of 10,000 numbers in step, each number | 1.74 (1.73–1.90) | 1.87 (1.83–1.91) | 0.25 (0.25–0.25) | 0.34 (0.34–0.34) |
| 12 columns of 10,000 entities in step, each number | 1.74 (1.71–1.92) | 1.74 (1.74–1.95) | 0.24 (0.24–0.24) | – |
| Read one `ArrayDynamic` and write the next, 1,000 items | 0.28 (0.28–0.29) | 0.28 (0.28–0.29) | 0.28 (0.28–0.29) | 0.28 (0.28–0.29) |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 1.26 (1.25–1.26) | 1.25 (1.25–1.26) | 0.70 (0.69–0.70) | – |
| The same, `ArrayBounded` | 1.26 (1.25–1.26) | 1.25 (1.25–1.25) | 1.25 (1.24–1.26) | – |
| The 12 `ArrayDynamic`s in step, each from 128 bytes further on than the one before | – | 0.36 (0.36–0.37) | – | – |
| Read one `ArrayDynamic` and write the next, from 128 bytes further on | – | 0.28 (0.28–0.29) | – | – |

- **With 32 arrays, the cure reads and adds faster than `main`.** #392 takes two to three times as long as `main`.
- **With 512, the cure reads a quarter slower than `main`, and adds a little faster.** #392 takes more than four times as long as `main` to read, and more than twice as long to add.
- **12 arrays in step are about seven times as fast.** With step 5, so are `ArrayBounded`s and an entity table's columns, which are slow on `main` too.
- **Step 2 of the cure matters most with many arrays:** without it, reading from 512 takes 3.15 ns, not 0.93.
- **Two arrays, or a copy from one to the next, make no difference here.** On AMD they may.

How far this goes, with cases that the script doesn't have:

| Nanoseconds | `main` | #392 | #392 with the cure | The cure, 640 bytes only |
|---|---|---|---|---|
| `Add` to a random one of 128 arrays | 2.35 (2.25–2.36) | 5.91 (5.79–5.99) | 1.72 (1.71–1.74) | 2.83 (2.79–3.12) |
| Read the first item of a random one of 128 arrays | 0.74 (0.58–0.74) | 2.47 (2.41–2.59) | 0.66 (0.66–0.67) | 1.93 (1.92–1.97) |
| `Add` to a random one of 1,024 arrays | 2.83 (2.73–2.87) | 7.52 (7.48–8.06) | 2.59 (2.55–2.59) | 5.14 (5.08–5.16) |
| Read the first item of a random one of 1,024 arrays | 0.79 (0.74–0.83) | 5.50 (5.36–6.13) | 1.12 (1.11–1.14) | 4.49 (4.42–5.32) |
| `Add` to a random one of 4,096 arrays | 3.31 (3.26–3.37) | 9.38 (9.33–10.03) | 4.35 (4.20–4.72) | 8.11 (7.83–8.14) |
| Read the first item of a random one of 4,096 arrays | 1.27 (1.27–1.29) | 9.95 (8.71–9.98) | 2.94 (2.79–3.11) | 9.34 (9.29–9.40) |
| Make an array that needs a new stack, and add one item | 123 (121–135) | 4,221 (4,129–4,335) | 4,144 (4,058–4,300) | – |

- **With 4,096 arrays, the cure reads more than twice as slowly as `main`,** so it isn't for thousands of small arrays. If they share one stack, the same takes 1.18 ns, and with inline arrays 0.69.
- **An array that needs a new stack is dear to make,** in #392 too. That's when more arrays are alive than ever before: after one is destroyed, its stack is used again.

### Why

To read an item, #392 and the cure load three values: the array's generation, its count and the item. In #392, all three are in one cache line, so they wait for it together. With the cure, the item is in the next line.

This is how many loads didn't find their memory in the L1 cache, or their page in the two TLBs, counted in one run of one layout:

| Misses for each read | L1 cache | L1 TLB | L2 TLB |
|---|---|---|---|
| 32 arrays, `main` | 0.0 | 0.0 | 0.0 |
| 32 arrays, #392 | 2.1 | 2.3 | 1.2 |
| 32 arrays, #392 with the cure | 0.0 | 0.0 | 0.0 |
| 32 arrays, the cure, 640 bytes only | 0.0 | 2.4 | 0.7 |
| 512 arrays, `main` | 0.2 | 0.0 | 0.0 |
| 512 arrays, #392 | 3.0 | 3.0 | 2.8 |
| 512 arrays, #392 with the cure | 0.9 | 1.8 | 0.0 |
| 512 arrays, the cure, 640 bytes only | 0.8 | 3.0 | 2.8 |
| 4,096 arrays, `main` | 3.5 | 0.0 | 0.0 |
| 4,096 arrays, #392 with the cure | 3.5 | 2.8 | 0.8 |
| 4,096 arrays on one shared stack | 3.2 | 0.0 | 0.0 |

- **Step 1 of the cure is for the L1 cache.** With it alone, the loads from 32 arrays find their memory in L1, but most don't find their page in the L1 TLB.
- **Step 2 is for the TLBs.** They're caches too, so pages that agree in some bits of their number push each other out.
- **4,096 arrays miss L1 about as often in all three.** But if each has a stack of its own, it's in a page of its own too, and the TLBs can't keep them all.
- **The 89 places are part of that:** in a trial with 1,021 places for the pages, the same read took 1.88 ns, not 2.94. But with 32 arrays that are 16 apart, a read took 0.74, not 0.66, and an `Add` 1.86, not 1.72.
- **Arrays in step are slow because of L1 too:** on `main`, 1.1 loads and stores for each number miss it, and with the cure 0.02.

This is what a read costs when it waits for the one before it and goes to a random place. 16 KB fits in L1, 8 MB in L2, and 128 MB in neither. About 0.7 ns of it is the loop's own work:

| In this much memory | Nanoseconds |
|---|---|
| 16 KB | 1.52 (1.51–1.52) |
| 256 KB | 3.81 (3.80–4.43) |
| 8 MB | 7.19 (7.18–8.19) |
| 128 MB | 83.3 (83.2–83.7) |

### Everything else

| Nanoseconds | `main` | #392 | #392 with the cure | `main`, no checks | #392, no checks |
|---|---|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 507,167 (503,875–541,167) | 11,166 (6,958–12,458) | 11,042 (6,917–12,292) | 472,500 (470,666–474,125) | 10,750 (6,958–12,209) |
| `Add` while it grows to 1,000,000 items | 2.83 (2.58–2.86) | 2.00 (1.98–2.01) | 1.99 (1.98–2.01) | 2.63 (2.60–2.66) | 1.90 (1.87–1.96) |
| `Add` with room, 1,000 items | 1.00 (1.00–1.25) | 0.88 (0.77–0.99) | 0.85 (0.80–0.89) | 0.51 (0.50–0.51) | 0.85 (0.79–1.04) |
| `Add` with room, 1,000,000 items, once | 1.15 (1.12–1.34) | 1.49 (1.49–1.49) | 1.49 (1.49–1.49) | 1.49 (1.44–1.49) | 1.43 (1.37–1.46) |
| `Add` with room, 1,000,000 items, ten times | 1.11 (1.11–1.13) | 1.45 (1.44–1.47) | 1.46 (1.45–1.47) | 1.48 (1.47–1.49) | 1.39 (1.36–1.41) |
| Make an array, add 16 items and destroy it | 491 (482–494) | 79.6 (75.5–81.4) | 83.6 (80.0–85.0) | 295 (290–301) | 42.6 (42.4–43.8) |
| Read by index, 1,000 items | 0.94 (0.52–0.98) | 0.75 (0.75–0.75) | 0.75 (0.72–0.75) | 0.50 (0.49–0.50) | 0.49 (0.46–0.51) |
| Read by span, 1,000 items | 0.24 (0.23–0.25) | 0.24 (0.23–0.25) | 0.25 (0.24–0.25) | 0.24 (0.23–0.25) | 0.23 (0.23–0.24) |
| Read a new array of 1,000,000 items in a random order, once | 1.46 (1.44–1.50) | 2.83 (2.82–2.87) | 2.85 (2.81–2.88) | 1.38 (1.31–1.40) | 2.71 (2.61–2.80) |
| The same, ten times | 1.15 (1.13–1.16) | 1.32 (1.31–1.36) | 1.33 (1.31–1.35) | 1.06 (1.04–1.07) | 1.23 (1.22–1.26) |
| Get a component of one of 10,000 entities | 9.16 (8.93–10.11) | 9.59 (8.73–9.61) | 9.58 (8.69–9.60) | 7.86 (6.93–8.78) | 7.64 (6.68–8.54) |
| Get a component of one of 100,000 entities | 9.18 (8.72–9.90) | 9.62 (8.99–9.82) | 9.45 (8.74–9.65) | 7.91 (6.96–8.76) | 7.74 (6.77–8.59) |
| Make an entity | 97.7 (97.0–100.9) | 92.1 (90.7–92.2) | 92.0 (91.0–93.8) | 86.2 (84.1–88.2) | 78.7 (77.7–80.9) |
| Destroy an entity | 31.5 (30.7–32.7) | 31.0 (29.8–31.9) | 31.4 (29.1–32.1) | 28.5 (28.0–29.6) | 28.5 (27.8–30.0) |
| Replace an entity, one of 100,000 | 124 (121–126) | 122 (120–123) | 122 (121–123) | 109 (106–111) | 110 (107–113) |
| Add and remove a tag | 122 (118–125) | 119 (114–122) | 118 (114–123) | 108 (106–110) | 107 (107–111) |
| Loop over entities | 0.64 (0.64–0.65) | 0.64 (0.64–0.65) | 0.63 (0.63–0.63) | 0.64 (0.64–0.64) | 0.64 (0.64–0.65) |
| The longest pause while making 100,000 entities | 188,167 (186,958–189,541) | 194,125 (191,583–196,875) | 196,459 (193,417–200,125) | 160,750 (159,667–164,083) | 200,042 (197,000–216,792) |
| Add with an adder, 1,000 items | – | 0.48 (0.28–0.48) | 0.48 (0.48–0.49) | – | 0.28 (0.28–0.47) |
| Add with an adder, 1,000,000 items | – | 0.48 (0.47–0.49) | 0.48 (0.47–0.48) | – | 0.47 (0.45–0.47) |
| `AddMany`, 1,000 items | – | 0.43 (0.42–0.43) | 0.43 (0.43–0.43) | – | 0.43 (0.39–0.44) |
| `AddMany`, 1,000,000 items | – | 0.38 (0.38–0.38) | 0.38 (0.38–0.38) | – | 0.38 (0.37–0.38) |
| Make an array on a shared stack, add 16 items and destroy it | – | 26.6 (26.0–30.6) | 26.1 (20.5–28.0) | – | 14.1 (13.1–14.8) |
| The same with an adder | – | 15.8 (14.2–17.6) | 17.3 (14.1–17.3) | – | 14.6 (11.6–14.8) |
| `Add` with room, above an array of 400 KB, 1,000 items | – | 1.14 (1.13–1.15) | 1.16 (1.05–1.16) | – | 1.13 (1.06–1.22) |
| Read by index there | – | 0.75 (0.75–0.75) | 0.75 (0.75–0.75) | – | 0.49 (0.48–0.50) |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | – | 1.15 (1.13–1.16) | 1.16 (1.13–1.36) | – | 1.10 (1.00–1.17) |
| `Add` with room there, 1,000,000 items | – | 1.49 (1.49–1.49) | 1.49 (1.49–1.49) | – | 1.46 (1.40–1.49) |

- **The cure changes none of these** by more than 2%, or their ranges overlap.
- **#392 makes some things slower than on `main`:** `Add` with room for 1,000,000 items, the first reads of a large new array, and the longest pause while making entities. Without checks, it's `Add` with room for 1,000 items instead of 1,000,000.

### The games

| Seconds to replay | `main` | #392 | #392 with the cure |
|---|---|---|---|
| ArenaOS | 4.09 (4.02–4.53) | 4.07 (4.02–4.49) | 4.11 (3.99–4.52) |
| PlanetOS | 2.26 (2.12–2.39) | 2.23 (2.10–2.35) | 2.27 (2.19–2.33) |

- **They take as long on all three:** the ranges overlap. Each number is the middle of six runs, with the shortest and the longest.
- **They hardly wait for data:** in about a tenth of arenaOS's cycles, and in a few percent of planetOS's. So fewer misses of data can't win much more than that in them.

## Reading the numbers

- **Where the code lies changes the time.** On the Mac, getting a component of one of 10,000 entities on `main` takes 9.2 ns, but 10.1 with one of the five layouts, each time. So the script builds every version five times, with the same random padding between their functions.
- **A difference counts only if it's larger than the ranges** behind the numbers. They're the lowest and the highest of the five layouts.
- **On a CPU with fast and slow cores,** Windows chooses which ones run the programs. To keep them on the fast ones, start the script in `cmd`, after `set TMP=C:\t`, with `start /b /wait /affinity FF dotnet src/cs/scripts/TimeArrays.cs`, where `FF` is their mask. Its programs inherit that.
- **Compare a computer with itself,** one version with another.
