# Timing the arrays

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

| Version | Commit | What it is |
|---|---|---|
| `main` | `ecfed16b` | Where #392 starts from: a full `ArrayDynamic` moves its items to a larger block |
| #392 | `9250a0b6` | As it was at first: each `ArrayDynamic` reserves 2 GB of addresses and gets memory as it grows, so its items never move |
| #392 with the cure | `dfcf6db1` | Steps 1 to 5 of [the cure](#the-cure) |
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

A MacBook Air (Apple M4, macOS 27.2). These numbers show which differences to expect, not how large they are elsewhere.

**They're CPU cycles, not nanoseconds,** because other programs kept the Mac busy and warm. That changes how long a cycle takes, and much less how many of them a thread needs.

- **The script gives nanoseconds,** so compare only how many times as long one version takes as another. Counting cycles needs a function that only macOS has.
- **4 cycles are about 1 nanosecond here,** says a comparison with 92 times from when the Mac was cool. Where a thread waits for memory, such as in the longest `Add` on `main`, it was about 3.
- **Each number is the middle of five layouts of the code,** each the better of two runs, with the lowest and the highest.

### Many arrays, and where they start

| Cycles | `main` | #392 | #392 with the cure | The cure, 640 bytes only |
|---|---|---|---|---|
| Read the first item of a random one of 2 arrays | 3.00 (2.34–3.00) | 2.63 (2.62–2.64) | 2.62 (2.61–2.62) | 2.62 (2.62–3.00) |
| `Add` to a random one of 32 arrays | 9.53 (8.87–9.67) | 18.9 (18.5–20.6) | 6.91 (6.90–7.00) | 9.02 (9.00–9.04) |
| Read the first item of a random one of 32 arrays | 3.00 (2.33–3.00) | 8.42 (8.28–11.42) | 2.66 (2.65–2.67) | 4.57 (4.55–4.87) |
| `Add` to a random one of 512 arrays | 10.0 (9.7–10.2) | 23.7 (23.6–23.9) | 9.47 (9.41–9.51) | 16.0 (15.9–16.4) |
| Read the first item of a random one of 512 arrays | 3.00 (2.35–3.00) | 14.2 (13.8–16.4) | 3.78 (3.76–3.87) | 12.9 (12.7–15.4) |
| `Add` to a random one of 32 of the 512, each 16 after the one before | 9.47 (8.71–9.52) | 19.7 (19.6–21.1) | 6.99 (6.84–6.99) | 9.19 (9.17–9.49) |
| Read the first item of a random one of those 32 | 3.00 (2.56–3.00) | 13.4 (9.0–13.6) | 2.68 (2.67–2.68) | 4.62 (4.59–4.91) |
| 6 `ArrayBounded`s of 10,000 numbers in step, each number | 0.78 (0.75–0.80) | 0.77 (0.74–0.79) | 0.62 (0.62–0.62) | – |
| 12 `ArrayBounded`s of 10,000 numbers in step, each number | 7.93 (7.20–8.08) | 7.27 (7.21–8.08) | 0.97 (0.97–0.97) | – |
| 12 `ArrayBounded`s of 300,000 numbers in step, each number | 7.25 (7.22–8.06) | 7.25 (7.15–7.33) | 1.10 (1.09–1.10) | – |
| 6 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.78 (0.75–0.85) | 1.08 (0.99–1.13) | 0.62 (0.61–0.62) | 0.75 (0.72–0.77) |
| 12 `ArrayDynamic`s of 10,000 numbers in step, each number | 7.31 (7.29–7.99) | 7.68 (7.62–8.05) | 1.00 (1.00–1.00) | 1.38 (1.38–1.38) |
| 12 columns of 10,000 entities in step, each number | 7.39 (7.17–8.24) | 7.36 (7.35–8.20) | 0.97 (0.97–0.97) | – |
| Read one `ArrayDynamic` and write the next, 1,000 items | 1.16 (1.15–1.16) | 1.15 (1.15–1.16) | 1.16 (1.15–1.16) | 1.15 (1.15–1.16) |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 5.07 (5.04–5.14) | 5.05 (4.96–5.11) | 2.93 (2.82–2.94) | – |
| The same, `ArrayBounded` | 5.03 (5.03–5.11) | 5.06 (5.03–5.08) | 5.05 (5.03–5.08) | – |
| The 12 `ArrayDynamic`s in step, each from 128 bytes further on than the one before | – | 1.47 (1.47–1.48) | – | – |
| Read one `ArrayDynamic` and write the next, from 128 bytes further on | – | 1.15 (1.15–1.16) | – | – |

- **With 32 arrays, the cure reads as fast as `main` and adds faster.** #392 takes two to three times as long as `main`.
- **With 512, the cure reads a quarter slower than `main`, and adds about as fast.** #392 takes almost five times as long as `main` to read, and more than twice as long to add.
- **12 arrays in step are about seven times as fast.** With step 5, so are `ArrayBounded`s and an entity table's columns, which are slow on `main` too.
- **Step 2 of the cure matters most with many arrays:** without it, reading from 512 takes 12.9 cycles, not 3.78.
- **Two arrays, or a copy from one to the next, make no difference here.** On AMD they may.

How far this goes, with cases that the script doesn't have:

| Cycles | `main` | #392 | #392 with the cure | The cure, 640 bytes only |
|---|---|---|---|---|
| `Add` to a random one of 128 arrays | 9.02 (8.90–9.51) | 24.6 (18.2–25.1) | 6.95 (6.83–7.00) | 11.5 (11.3–12.7) |
| Read the first item of a random one of 128 arrays | 3.00 (2.36–3.01) | 10.0 (10.0–10.8) | 2.67 (2.65–2.68) | 8.16 (8.02–8.27) |
| `Add` to a random one of 1,024 arrays | 11.3 (11.0–11.5) | 27.2 (26.7–29.6) | 10.4 (10.2–10.6) | 20.6 (20.1–22.8) |
| Read the first item of a random one of 1,024 arrays | 3.28 (3.24–3.36) | 21.8 (20.7–23.0) | 4.49 (4.47–4.56) | 18.7 (18.4–22.5) |
| `Add` to a random one of 4,096 arrays | 13.3 (13.1–13.7) | 33.5 (32.2–35.8) | 18.0 (17.4–19.1) | 29.2 (28.3–31.4) |
| Read the first item of a random one of 4,096 arrays | 5.25 (5.14–5.39) | 31.9 (30.8–35.3) | 12.3 (12.3–13.5) | 34.4 (33.0–39.1) |
| Make an array that needs a new stack, and add one item | 540 (531–549) | 14,389 (13,729–14,582) | 14,422 (14,210–15,428) | 14,290 (13,823–14,829) |

- **With 4,096 arrays, the cure reads more than twice as slowly as `main`,** so it isn't for thousands of small arrays. If they share one stack, the same takes 4.9 cycles, and with inline arrays 2.9.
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
- **The 89 places are part of that:** in a trial with 1,021 places for the pages, the same read took 8.1 cycles, not 12.3. But with 32 arrays that are 16 apart, a read took 3.0, not 2.7, and an `Add` 7.5, not 6.9.
- **Arrays in step are slow because of L1 too:** on `main`, 1.1 loads and stores for each number miss it, and with the cure 0.02.

This is what a read costs when it waits for the one before it and goes to a random place. 16 KB fits in L1, 8 MB in L2, and 128 MB in neither. About 3 of the cycles are the loop's own work:

| In this much memory | Cycles |
|---|---|
| 16 KB | 6.26 (6.26–6.27) |
| 256 KB | 16.8 (16.8–19.6) |
| 8 MB | 31.9 (31.7–36.4) |
| 128 MB | 290 (254–343) |

### Everything else

| Cycles | `main` | #392 | #392 with the cure | `main`, no checks | #392, no checks |
|---|---|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 1,706,921 (1,634,277–2,339,701) | 44,384 (22,484–49,922) | 42,013 (21,347–44,099) | 1,585,668 (1,305,736–1,936,382) | 39,426 (20,634–59,081) |
| `Add` while it grows to 1,000,000 items | 10.2 (9.8–11.0) | 8.09 (8.04–8.30) | 8.05 (7.98–8.22) | 9.71 (9.29–10.11) | 8.22 (7.86–8.29) |
| `Add` with room, 1,000 items | 5.02 (4.07–5.02) | 3.70 (3.49–4.34) | 4.04 (3.06–4.18) | 2.04 (2.04–2.81) | 3.87 (3.29–4.55) |
| `Add` with room, 1,000,000 items, once | 5.35 (4.52–5.38) | 6.00 (6.00–6.01) | 6.00 (6.00–6.01) | 6.00 (6.00–6.01) | 6.00 (6.00–6.01) |
| `Add` with room, 1,000,000 items, ten times | 4.50 (4.36–5.49) | 6.00 (6.00–6.01) | 6.00 (6.00–6.01) | 6.00 (6.00–6.00) | 6.00 (6.00–6.02) |
| Make an array, add 16 items and destroy it | 1,969 (1,951–1,975) | 335 (323–344) | 348 (338–356) | 1,192 (1,175–1,203) | 170 (169–176) |
| Read by index, 1,000 items | 3.03 (3.03–4.03) | 3.03 (3.03–3.03) | 3.03 (3.02–3.03) | 2.04 (2.03–2.13) | 2.04 (2.04–2.04) |
| Read by span, 1,000 items | 1.04 (1.04–1.04) | 1.04 (1.04–1.04) | 1.04 (1.04–1.04) | 1.04 (1.03–1.04) | 1.03 (1.03–1.04) |
| Read a new array of 1,000,000 items in a random order, once | 5.25 (4.99–6.46) | 9.94 (8.19–10.90) | 9.79 (7.55–11.03) | 5.35 (5.10–7.77) | 8.87 (7.11–10.83) |
| The same, ten times | 4.46 (4.02–4.64) | 4.93 (4.61–5.50) | 4.89 (4.51–5.42) | 3.94 (3.79–5.57) | 4.67 (4.05–4.95) |
| Get a component of one of 10,000 entities | 37.0 (36.0–40.7) | 37.8 (35.0–38.8) | 37.7 (35.0–37.8) | 31.8 (28.0–31.8) | 30.9 (30.8–34.4) |
| Get a component of one of 100,000 entities | 37.0 (36.1–39.8) | 38.0 (35.2–39.0) | 38.8 (35.2–38.9) | 32.0 (28.1–32.0) | 31.1 (31.1–34.6) |
| Make an entity | 391 (378–410) | 370 (366–373) | 375 (363–378) | 348 (337–351) | 314 (311–323) |
| Destroy an entity | 132 (124–138) | 123 (122–133) | 127 (121–133) | 116 (113–122) | 113 (111–119) |
| Replace an entity, one of 100,000 | 505 (502–519) | 500 (496–551) | 507 (484–522) | 438 (431–448) | 428 (418–502) |
| Add and remove a tag | 479 (471–504) | 475 (464–505) | 485 (468–502) | 443 (431–454) | 430 (429–465) |
| Loop over entities | 2.58 (2.57–2.61) | 2.60 (2.59–2.62) | 2.55 (2.54–2.55) | 2.58 (2.56–2.60) | 2.59 (2.57–2.60) |
| The longest pause while making 100,000 entities | 785,152 (687,982–802,662) | 834,167 (735,836–864,232) | 815,759 (734,319–875,499) | 681,879 (618,549–702,596) | 780,392 (734,019–804,219) |
| Add with an adder, 1,000 items | – | 2.04 (1.14–2.04) | 2.04 (2.04–2.04) | – | 2.03 (1.14–2.03) |
| Add with an adder, 1,000,000 items | – | 2.00 (2.00–2.00) | 2.00 (2.00–2.00) | – | 2.00 (2.00–2.00) |
| `AddMany`, 1,000 items | – | 1.75 (1.74–1.76) | 1.74 (1.73–1.76) | – | 1.74 (1.73–1.76) |
| `AddMany`, 1,000,000 items | – | 1.46 (1.43–1.53) | 1.47 (1.43–1.54) | – | 1.50 (1.43–1.54) |
| Make an array on a shared stack, add 16 items and destroy it | – | 94.2 (93.1–105.9) | 84.0 (83.0–94.5) | – | 59.0 (58.0–62.0) |
| The same with an adder | – | 70.0 (57.3–72.0) | 69.0 (55.3–70.0) | – | 61.0 (47.0–61.0) |
| `Add` with room, above an array of 400 KB, 1,000 items | – | 4.62 (4.60–4.65) | 4.67 (4.66–4.74) | – | 4.97 (4.79–4.99) |
| Read by index there | – | 3.03 (3.03–3.03) | 3.03 (3.02–3.03) | – | 2.03 (2.03–2.03) |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | – | 4.34 (4.00–5.86) | 4.31 (3.97–5.92) | – | 4.00 (3.68–5.62) |
| `Add` with room there, 1,000,000 items | – | 6.00 (6.00–6.02) | 6.00 (6.00–6.01) | – | 6.00 (6.00–6.00) |

- **The cure changes none of these** by more than 2%, or their ranges overlap.
- **#392 makes some things slower than on `main`:** `Add` with room for 1,000,000 items, and the first reads of a large new array. Without checks, it's `Add` with room for 1,000 items instead, and the longest pause while making entities.
- **`main` reads by index in 3 or 4 cycles,** mostly 4, from run to run.

### The games

| Billion cycles to replay | `main` | #392 | #392 with the cure |
|---|---|---|---|
| ArenaOS | 16.89 (16.72–17.30) | 16.79 (16.72–17.30) | 16.83 (16.74–17.60) |
| PlanetOS | 40.86 (35.21–41.19) | 40.61 (34.26–41.10) | 40.54 (34.27–40.72) |

- **They take as long on all three:** the ranges overlap. Each number is the middle of eight runs, with the lowest and the highest.
- **planetOS takes more cycles on a busy Mac,** probably because more of it runs on slow cores. On a calm one it was 33.5 billion, on `main` and in #392.
- **They hardly wait for data:** in about a tenth of arenaOS's cycles, and in a few percent of planetOS's. So fewer misses of data can't win much more than that in them.

## Reading the numbers

- **Where the code lies changes the time.** On the Mac, getting a component of one of 10,000 entities on `main` takes 37 cycles, but 41 with one of the five layouts, each time. So the script builds every version five times, with the same random padding between their functions.
- **A difference counts only if it's larger than the ranges** behind the numbers. They're the lowest and the highest of the five layouts.
- **On a CPU with fast and slow cores,** Windows chooses which ones run the programs. To keep them on the fast ones, start the script in `cmd`, after `set TMP=C:\t`, with `start /b /wait /affinity FF dotnet src/cs/scripts/TimeArrays.cs`, where `FF` is their mask. Its programs inherit that.
- **Compare a computer with itself,** one version with another.
