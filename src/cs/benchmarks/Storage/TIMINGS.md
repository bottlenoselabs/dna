# Timing the arrays

**On this branch, the script times other versions,** and writes its tables to another file: see [Larger pages of memory](../../../../large-pages/README.md). The rest of this page is about #392.

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

[The script](#running-it) times these, and so do the tables [on Windows](#on-windows):

| Version | Commit | What it is |
|---|---|---|
| `main` | `0a7e6398` | What the newest #392 starts from |
| #392 | `3b887b1c` | With steps 1 to 4 of [the cure](#the-cure), and a `Memory.Stack` for each thread |
| #392, changed | `717dcbe4` | The same with [four changes for Windows](#what-392-should-change-for-windows), which aren't in #392 yet |

The tables [on a Mac](#on-a-mac) are of older ones:

| Version | Commit | What it is |
|---|---|---|
| `main` | `ecfed16b` | Where #392 started from: a full `ArrayDynamic` moves its items to a larger block |
| #392 | `9250a0b6` | As it was at first: each `ArrayDynamic` reserves 2 GB of addresses and gets memory as it grows, so its items never move |
| #392 with the cure | `dfcf6db1` | Steps 1 to 5 of [the cure](#the-cure). #392 has steps 1 to 4 now, but [growing and making arrays](#what-392-should-change-for-windows) got slower since, at least on Windows |
| The cure, 640 bytes only | `1e8400d4` | The same without step 2, to see how much that one does |

The columns with "no checks" are builds without DNA's [checks](../../../../docs/02-making-a-game/07-logging.md#checks). Games usually keep them, so look at the other columns first.

## What was wrong with #392 at first

Its first timings missed three things. The first is worse on AMD, where [two arrays are already too many](#what-windows-answered).

**Many arrays pushed each other out of the L1 cache:**

- A CPU decides by an address' last 12 to 14 bits where it keeps the memory in L1. It has room for only 8 to 12 pieces that agree in those bits.
- Every array started at the same place in its page. So when a loop used more arrays than fit, each read threw out what another array needed next.
- Large blocks from the C library do the same, on a Mac and, from 1 MB on, [on Windows](#what-windows-answered): those of an `ArrayBounded`, of an entity table's columns, and on `main` of a large `ArrayDynamic`.

**Every array took at least 64 KB.** So about 1,000 arrays of one item filled the default budget of 64 MB, and the game ended.

**On Windows, its arrays got slow memory more often than `main`'s,** because they all started at the same place in 16 MB. Random reads in a few megabytes then take up to five times as long: see [slow memory](#slow-memory-on-windows).

### The cure

1. Each array starts 640 bytes further on in its page than the one before, and its first item is at the start of a cache line.
2. Each array also starts one page further on, inside its 2 GB. That's for the TLB, a CPU's small table of page addresses, which has places like L1's: see [why](#why). On AMD, it's for L1 too, and [starting further apart](#what-392-should-change-for-windows) is better.
3. After 89 arrays, both start over. That's a prime number, so of 32 arrays that are 8, 16 or 64 apart, as when a game goes over the same array of many things, at most 6 start at the same place in their page. L1 has room for those.
4. An array gets one page of memory at first, then as much again each time, but 1 MB at most. A destroyed one keeps up to 64 KB for the next, and only what the next one can use counts for the budget.
5. Each large block of the allocator starts 640 bytes further on too. That would be a pull request of its own, and on Windows it makes [the longest pause while making entities](#still-open-on-windows) longer.

## Running it

You need Git, a clone with the whole history, the .NET SDK that `global.json` names, the internet, and on x64 a CPU with AVX2. Zero C# comes from NuGet. You don't need Slang or the Vulkan SDK.

1. **On Windows, make a short folder** such as `C:\t`, and set the variable `TMP` to it in the same command as step 4. What the script builds has paths of up to 235 characters in there, and Windows may allow only 260 in all.
   - PowerShell: `$env:TMP = 'C:\t'; $env:MSBUILDDISABLENODEREUSE = 1; dotnet src/cs/scripts/TimeArrays.cs`
   - Git Bash: `TMP='C:\t' MSBUILDDISABLENODEREUSE=1 dotnet src/cs/scripts/TimeArrays.cs`
   - The line "The logs are in" shows which folder it uses.
   - Without the second variable, the builds leave idle processes behind, which hold memory while the arrays are timed: 8.7 GB after two runs.
2. **Check that the variable `CI` isn't set.** With it, a warning stops the build.
3. **Close other programs,** and plug a laptop in.
4. **From the repository's root, run this.** Claude should do that in the background, because it takes longer than a command may:

   ```bash
   MSBUILDDISABLENODEREUSE=1 dotnet src/cs/scripts/TimeArrays.cs
   ```

It builds the three versions in temporary work trees with Zero C#, and times them in turns. That takes 15 to 30 minutes on a Mac, and about 40 on [a Windows PC](#on-windows). The tables are in `artifacts/array-timings.md` too, until the next run replaces them.

| To time | Run |
|---|---|
| Everything quickly, to see whether it works | `dotnet src/cs/scripts/TimeArrays.cs 1` |
| Only the arrays and entities | `dotnet src/cs/scripts/TimeArrays.cs arrays` |
| Only the games | `dotnet src/cs/scripts/TimeArrays.cs games` |
| Only [slow memory](#slow-memory-on-windows), 20 runs of each | `dotnet src/cs/scripts/TimeArrays.cs slow` |
| With 10 layouts of the code, not 5 | `dotnet src/cs/scripts/TimeArrays.cs 10` |
| Another version, such as `717dcbe4~3` | Any of these, with its commit in place of the last one in `versions`, in `TimeArrays.cs` |

- **If something fails, look for `FAILED` in what it wrote.** The end of that step's log is below it.
- **If your user folder's name has a space,** set `NUGET_PACKAGES` to a folder without one. Zero C#'s linker may not find a file in a path with a space.
- **It can be silent for 5 minutes,** while a hot computer cools down.
- **If you stop it,** delete its `dna-` folder in the temporary folder, and run `git worktree prune`.
- `Program.cs` runs one case by its number, or all of them without one. The cases are in `TrialCases*.cs`, and `main` can't build the ones in files with `New` in their name.

## What Windows answered

A Mac couldn't answer these questions, because its CPU has other caches and its pages are larger. [A Windows PC](#on-windows) with an AMD Ryzen 5 3600 (Zen 2) did, mostly with the older versions. An Intel CPU or a newer one from AMD may differ.

| Question | Answer |
|---|---|
| Were a few arrays enough to be slow in #392 at first? | Yes. A loop through 6 at once took 1.6 times as long as on `main`, and through 12, 7.7 times |
| What does step 2 of the cure do? | It's for many arrays: a read from one of 128 takes 1.3 ns with it, and 6.5 without. Up to 16 arrays, step 1 is enough |
| Are 128 bytes between arrays enough, or must it be 640? | 128 are as good |
| Does step 3 hold with pages of 4 KB? | Yes. A read from one of 32 arrays takes 1.13 ns, and as long if they're 16 apart |
| How dear is a new page? | About 300 ns in a small C program. With 256 items in a page, that's 1.2 ns for each: a quarter of an `Add` while its array grows |
| Do large blocks need the cure too? | Yes, from 1 MB on. A loop through 12 blocks of 1.2 MB at once takes 6.7 ns for each number, and 0.51 with step 5 |
| How dear is an array that needs a new stack? | With 2,000 of them, 7.7 µs each, and 2.9 with [the changes](#what-392-should-change-for-windows). On `main`, it's 0.52 |

Another small C program shows why the first three are so; neither is in this branch. It reads from arrays that are 2 GB apart, and each read waits for the one before:

| Nanoseconds for a read from one of | 2 arrays | 32 arrays | 80 arrays |
|---|---|---|---|
| At the same place, as in #392 at first | 5.0 | 5.0 | 30 |
| Each 640 or 128 bytes further on, as in step 1 | 0.95 | 3.3 | 30 |
| Each one page further on, as in step 2 | 0.95 | 3.3 | 4.6 |
| Both | 0.95 | 0.95 | 2.6 |

- **Two arrays are already too many for AMD's L1.** It finds memory by a hash of address bits 12 to 27, says [a paper](https://misc0110.net/files/takeaway.pdf) (section 3.2). Arrays 2 GB apart agree in these. On Zen 5, whose hash [has more bits](https://doi.org/10.3929/ethz-c-000809158), it may take three.
- **[DNA's row with 2 arrays](#many-arrays-on-windows) hid that,** because its reads don't wait for each other: 1.22 ns in #392 at first, and 1.12 now.
- **With 80 arrays, a read misses the TLB too,** if they all use the same page of their 2 GB.
- **Windows' heap** puts blocks of less than 1 MB right after each other, so each starts at another place in its page.

## On Windows

A desktop PC with an AMD Ryzen 5 3600 and Windows 11 26H2. Each number is the middle of five layouts of the code, each the better of two runs, with the lowest and the highest.

- **#392 is good here, and better with [four changes](#what-392-should-change-for-windows).** With checks, 14 of the 48 rows in the two large tables are faster with them, and none is slower. An `Add` to one of [32 arrays that are 16 apart](#many-arrays-on-windows) is, by 8%.
- **With the changes and with checks, nothing is slower than on `main` with up to 32 arrays.** The exceptions are making an array that needs a new stack, and using 32 that are 89 apart.
- **With more arrays at once, [some things are slower](#many-arrays-on-windows).** Without checks, [reading by index](#everything-else-on-windows) is too, and an `Add` to one of 32 arrays that are 16 apart.
- **Memory was good in these runs, and heat never slowed them.** At other times, random reads in a few megabytes are [much slower](#slow-memory-on-windows).

### What #392 should change for Windows

`717dcbe4` has four changes, each in a commit of its own. They change every platform, but were timed and tested only on Windows:

1. **Spread the stacks over 16 MB.** They start in 4,091 pages in turn, each 1,931 after the one before. What a stack gets when it grows ends at a multiple of 64 KB of addresses. In #392:
   - They start in 89 pages in turn. That's too few for 1,000 arrays, whose pages push each other out of the TLB.
   - All start near one of two places in 16 MB, so many can get [slow memory](#slow-memory-on-windows) at once.
   - What they get ends in the middle of 64 KB, which makes arrays of 1,000,000 items slower.
2. **Let Zero C# inline `ArrayDynamic<T>.Destroy` again.** Since `9a314035`, it isn't, so its caller can't keep the two fields of the `ArrayDynamic` in registers. A loop with `Add` in the same function reads them from memory each time.
3. **Inline three small functions that each new array calls,** and read before an atomic change in `MemoryBudget.Add`.
4. **Reserve the addresses of 16 stacks at once.** Windows takes about as long for that as for one stack, and longer the more stacks there are.

This is what each adds to the ones before it, with checks. These are other runs than in the tables below:

| Nanoseconds | #392 | With 1 | With 1 and 2 | With 1 to 3 | With all four |
|---|---|---|---|---|---|
| Read the first item of a random one of 1,024 arrays | 5.40 (5.31–5.43) | 1.70 (1.69–1.72) | 1.70 (1.70–1.72) | 1.70 (1.69–1.71) | 1.70 (1.69–1.71) |
| Read a new array of 1,000,000 items in a random order, ten times | 7.17 (7.04–7.25) | 6.48 (6.39–6.58) | 6.41 (6.40–6.47) | 6.57 (6.41–6.67) | 6.54 (6.47–6.62) |
| Add with an adder, 1,000,000 items | 0.88 (0.87–0.90) | 0.69 (0.67–0.70) | 0.69 (0.67–0.71) | 0.69 (0.66–0.73) | 0.68 (0.66–0.69) |
| `Add` while an array grows to 1,000,000 items | 4.50 (4.45–4.56) | 4.37 (4.32–4.45) | 3.64 (3.60–3.66) | 3.65 (3.63–3.91) | 3.61 (3.59–3.63) |
| Make an array, add 16 items and destroy it | 226 (223–228) | 224 (222–226) | 213 (212–217) | 206 (201–213) | 214 (203–217) |
| The same on `Memory.Stack` | 74.4 (73.4–97.4) | 96.1 (75.7–98.5) | 56.5 (55.8–58.5) | 53.1 (51.7–54.1) | 52.5 (52.2–53.6) |
| Make an array that needs a new stack, and add one item | 7,943 (7,802–8,213) | 8,046 (7,688–8,222) | 7,922 (7,767–8,148) | 7,991 (7,379–8,258) | 2,952 (2,856–3,011) |

- **Take the first change, not `c6bdee58`,** this branch's older way to spread them. There, stacks that are 16 apart are always a multiple of 16 pages apart, so their pages push each other out of the TLB. With 256 such arrays, a read takes 2.92 ns, and 1.71 in #392.
- **Arrays that are 1 to 64 apart are all fast, as in #392.** Among 128 or 256 of them, no read takes longer than 1.8 ns. With `c6bdee58`, it took up to 4.3.
- **Time all four on a Mac before #392 takes them,** and the first alone, which is `717dcbe4~3`. Stacks start in 1,019 pages there. In [a trial with 1,021](#why), 32 arrays that are 16 apart got 8 to 12% slower, probably because they were always 16 pages apart. Now they aren't.
- **Without the second, the row with `Memory.Stack` jumps** between 74 and 98 ns from run to run, in #392 too.
- **The fourth is the most code,** and helps only while more arrays are alive than ever before. Then each of 100 takes 2.8 µs to make, and 3.7 without it. With 10,000, it's 2.9 and 35.
- **The fourth also keeps a new stack cheap with a smaller `MaximumStackBytes`.** With 1 GB, each of 2,000 takes 67 µs in #392, and 2.9 with it. Windows is slow at reserving many blocks of more than 256 MB, up to 2 GB.
- **The fourth may win nothing on a Mac,** if macOS takes longer for 16 stacks than for one. Then only Windows should reserve 16 at once.
- **Not worth it:** inlining `AsSpan`, `Clear` and `GetEnumerator` too won nothing. With 24 places in a page for the first item, not 16, a read from 128 arrays was 6% faster, but some others were up to 2% slower.
- **All tests pass on this PC with the changes,** in Debug and Release, with other programs' Vulkan layers turned off.

### Many arrays on Windows

| Nanoseconds | `main` | #392 | #392, changed | `main`, no checks | #392, changed, no checks |
|---|---|---|---|---|---|
| Read the first item of a random one of 2 arrays | 1.19 (1.19–1.19) | 1.12 (1.12–1.12) | 1.12 (1.12–1.12) | 0.98 (0.98–0.99) | 0.81 (0.81–0.81) |
| Read the first item of a random one of 32 arrays | 1.20 (1.20–1.20) | 1.12 (1.12–1.12) | 1.12 (1.12–1.12) | 0.99 (0.99–0.99) | 0.82 (0.82–0.82) |
| Read the first item of a random one of 128 arrays | 1.20 (1.20–1.20) | 1.29 (1.28–1.30) | 1.30 (1.29–1.30) | 1.00 (1.00–1.00) | 0.96 (0.94–0.96) |
| Read the first item of a random one of 512 arrays | 1.62 (1.62–1.62) | 1.63 (1.61–1.64) | 1.61 (1.61–1.61) | 1.54 (1.54–1.54) | 1.18 (1.18–1.18) |
| Read the first item of a random one of 1,024 arrays | 1.88 (1.87–1.90) | 5.52 (5.43–5.60) | 1.70 (1.70–1.71) | 1.80 (1.78–1.80) | 1.27 (1.27–1.29) |
| Read the first item of a random one of 4,096 arrays | 2.75 (2.75–2.76) | 17.3 (17.2–17.5) | 15.8 (15.7–16.1) | 2.50 (2.50–2.53) | 15.4 (15.3–15.6) |
| Read the first item of a random one of 32 arrays, each 16 after the one before | 1.20 (1.20–1.20) | 1.12 (1.12–1.12) | 1.12 (1.12–1.12) | 0.99 (0.99–1.00) | 0.82 (0.82–0.82) |
| Read the first item of a random one of 256 arrays, each 16 after the one before | 1.82 (1.82–1.83) | 1.71 (1.71–1.71) | 1.69 (1.69–1.70) | 1.64 (1.63–1.64) | 1.27 (1.26–1.29) |
| Read the first item of a random one of 32 arrays, each 89 after the one before | 1.20 (1.20–1.20) | 1.91 (1.90–1.91) | 1.91 (1.90–1.91) | 1.05 (1.05–1.06) | 2.08 (1.98–2.12) |
| Make an array that needs a new stack, and add one item | 518 (512–564) | 7,738 (7,700–7,838) | 2,937 (2,910–3,011) | 323 (316–333) | 2,869 (2,816–2,936) |
| 6 `ArrayBounded`s of 10,000 numbers in step, each number | 0.48 (0.48–0.49) | 0.48 (0.48–0.49) | 0.48 (0.48–0.52) | 0.48 (0.48–0.48) | 0.48 (0.48–0.52) |
| 12 `ArrayBounded`s of 10,000 numbers in step, each number | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) | 0.50 (0.50–0.51) |
| 12 `ArrayBounded`s of 300,000 numbers in step, each number | 6.70 (6.68–6.71) | 6.71 (6.69–6.72) | 6.71 (6.68–6.71) | 6.70 (6.69–6.72) | 6.71 (6.69–6.72) |
| 6 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.48 (0.48–0.49) | 0.48 (0.48–0.48) | 0.48 (0.48–0.91) | 0.48 (0.48–0.49) | 0.48 (0.48–0.48) |
| 12 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.51 (0.50–0.56) | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) |
| 12 columns of 10,000 entities in step, each number | 0.51 (0.50–0.52) | 0.51 (0.50–0.51) | 0.51 (0.50–0.51) | 0.50 (0.50–0.50) | 0.50 (0.50–0.51) |
| Read one `ArrayDynamic` and write the next, 1,000 items | 0.76 (0.73–0.76) | 0.73 (0.72–0.73) | 0.73 (0.72–0.73) | 0.73 (0.73–0.73) | 0.73 (0.73–0.73) |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 1.16 (1.16–1.17) | 1.03 (1.02–1.03) | 1.03 (1.03–1.03) | 1.17 (1.17–1.19) | 1.02 (1.02–1.04) |
| The same, `ArrayBounded` | 1.15 (1.15–1.24) | 1.16 (1.15–1.17) | 1.15 (1.15–1.16) | 1.15 (1.15–1.17) | 1.15 (1.14–1.15) |

- **Up to 512 arrays, a read is as fast as on `main` or faster,** except with 128, where it takes 8% longer, and with 32 that are 89 apart.
- **Thousands of small arrays stay slow:** with 4,096, a read takes 5.7 times as long as on `main`.
- **32 arrays that are 89 apart** start at the same place in their page, so L1 can't keep them all.
- **An array that needs a new stack** takes 5.7 times as long to make as on `main`, and in #392 15 times. That's the mean of 2,000.
- **12 `ArrayBounded`s of 300,000 numbers still push each other out of L1,** on `main` too. That's what step 5 of [the cure](#the-cure) is for.

An `Add` to one of many arrays jumps between a few speeds from run to run, on `main` too. So this is the mean of at least 79 runs, with checks. A difference of less than 7% isn't one here:

| Mean nanoseconds | `main` | #392 | #392, changed |
|---|---|---|---|
| `Add` to a random one of 32 arrays | 5.9 | 4.3 | 4.2 |
| `Add` to a random one of 128 arrays | 5.3 | 6.6 | 7.0 |
| `Add` to a random one of 512 arrays | 6.7 | 8.5 | 8.4 |
| `Add` to a random one of 1,024 arrays | 8.6 | 19.1 | 10.3 |
| `Add` to a random one of 4,096 arrays | 13.1 | 39.8 | 36.0 |
| `Add` to a random one of 32 arrays, each 16 after the one before | 4.6 | 4.2 | 4.5 |
| `Add` to a random one of 256 arrays, each 16 after the one before | 9.0 | 6.4 | 6.1 |

- **From 128 arrays on, an `Add` is slower than on `main`,** unless they're 16 apart: with 1,024, it takes 1.2 times as long, and 2.2 times in #392.
- **With 32 that are 16 apart, the third change makes an `Add` 8% slower than in #392.** The speeds are the same, but the slowest comes in 58% of the runs, not in 43%.
- **Without checks, an `Add` to one of those 32 is slower than on `main`:** 4.8 ns, and 3.4 there. It's the same in #392.

### Everything else on Windows

| Nanoseconds | `main` | #392 | #392, changed | `main`, no checks | #392, changed, no checks |
|---|---|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 5,615,300 (5,563,700–5,648,700) | 17,000 (15,800–19,700) | 15,600 (14,600–19,500) | 5,333,400 (5,293,500–5,346,400) | 15,000 (14,500–15,700) |
| `Add` while it grows to 1,000,000 items | 15.6 (15.5–15.8) | 4.48 (4.45–4.50) | 3.61 (3.59–3.66) | 13.7 (13.6–13.8) | 3.48 (3.45–3.60) |
| `Add` with room, 1,000 items | 2.20 (2.20–2.21) | 0.97 (0.97–1.21) | 0.97 (0.97–1.21) | 2.05 (2.05–2.06) | 0.75 (0.74–0.75) |
| `Add` with room, 1,000,000 items, once | 3.89 (3.68–4.21) | 3.33 (3.25–3.39) | 3.30 (3.26–3.37) | 3.80 (3.60–3.81) | 3.27 (3.21–3.30) |
| `Add` with room, 1,000,000 items, ten times | 3.70 (3.46–3.86) | 2.16 (1.34–2.17) | 2.13 (1.28–2.14) | 3.70 (3.56–3.72) | 2.04 (2.03–2.05) |
| Make an array, add 16 items and destroy it | 1,456 (1,449–1,497) | 224 (223–226) | 209 (203–216) | 787 (779–813) | 98.3 (97.9–102.3) |
| Read by index, 1,000 items | 1.21 (1.21–1.22) | 0.73 (0.73–0.78) | 0.74 (0.73–0.80) | 0.59 (0.58–0.59) | 0.65 (0.64–0.73) |
| Read by span, 1,000 items | 0.27 (0.27–0.27) | 0.27 (0.26–0.33) | 0.34 (0.26–0.35) | 0.27 (0.27–0.27) | 0.27 (0.26–0.33) |
| Read a new array of 1,000,000 items in a random order, once | 7.48 (7.35–7.78) | 7.86 (7.70–7.96) | 7.55 (7.34–7.67) | 7.01 (6.95–7.05) | 6.55 (6.47–6.59) |
| The same, ten times | 6.26 (6.10–6.42) | 7.05 (6.97–7.26) | 6.40 (6.28–6.46) | 5.90 (5.84–6.04) | 5.63 (5.59–5.73) |
| Get a component of one of 10,000 entities | 17.6 (17.5–18.8) | 18.2 (18.2–18.8) | 18.2 (18.1–19.0) | 15.6 (15.6–15.6) | 14.7 (14.5–14.7) |
| Get a component of one of 100,000 entities | 23.8 (23.7–23.9) | 23.7 (23.6–23.8) | 23.6 (23.6–23.8) | 19.9 (19.9–20.1) | 19.5 (19.5–19.6) |
| Make an entity | 292 (287–308) | 250 (247–255) | 245 (236–248) | 241 (238–251) | 207 (204–215) |
| Destroy an entity | 82.0 (78.1–84.4) | 65.1 (64.8–71.9) | 64.3 (62.6–71.4) | 69.7 (69.1–70.3) | 63.4 (62.3–63.8) |
| Replace an entity, one of 100,000 | 383 (374–398) | 348 (346–352) | 345 (341–354) | 310 (307–321) | 310 (298–313) |
| Add and remove a tag | 315 (303–331) | 255 (243–267) | 255 (250–277) | 272 (269–272) | 232 (231–242) |
| Loop over entities | 1.34 (1.33–1.34) | 1.34 (1.30–1.34) | 1.34 (1.34–1.34) | 1.34 (1.31–1.34) | 1.34 (1.34–1.34) |
| The longest pause while making 100,000 entities | 1,016,400 (1,011,800–1,021,900) | 889,900 (824,300–891,000) | 867,300 (836,800–889,300) | 1,004,700 (979,900–1,009,400) | 901,600 (856,200–909,600) |
| Add with an adder, 1,000 items | – | 0.50 (0.50–0.50) | 0.50 (0.50–0.50) | – | 0.50 (0.50–0.50) |
| Add with an adder, 1,000,000 items | – | 0.88 (0.87–0.89) | 0.68 (0.67–0.68) | – | 0.66 (0.64–0.68) |
| `AddMany`, 1,000 items | – | 0.66 (0.65–0.67) | 0.66 (0.65–0.68) | – | 0.67 (0.67–0.67) |
| `AddMany`, 1,000,000 items | – | 1.43 (1.39–1.44) | 1.09 (1.03–1.09) | – | 1.08 (1.03–1.08) |
| Make an array on a shared stack, add 16 items and destroy it | – | 72.8 (67.9–91.7) | 51.8 (50.6–52.2) | – | 24.6 (24.4–25.3) |
| The same with an adder | – | 47.0 (46.5–60.4) | 43.3 (42.9–45.7) | – | 22.7 (21.0–23.2) |
| `Add` with room, above an array of 400 KB, 1,000 items | – | 0.97 (0.97–1.21) | 0.97 (0.97–1.21) | – | 0.75 (0.74–0.75) |
| Read by index there | – | 0.75 (0.73–0.80) | 0.77 (0.73–0.80) | – | 0.64 (0.64–0.73) |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | – | 7.79 (7.72–7.95) | 7.39 (7.31–7.45) | – | 6.47 (6.42–6.54) |
| `Add` with room there, 1,000,000 items | – | 2.66 (2.45–3.16) | 2.81 (2.56–3.25) | – | 3.22 (2.94–3.33) |
| Make an array on `Memory.Stack`, add 16 items and destroy it | – | 78.1 (75.9–97.4) | 52.2 (52.1–54.1) | – | 31.8 (31.3–33.3) |

- **With checks, one row is slower in #392 than on `main`:** 1,000,000 items in a random order, ten times, by 13%. With the changes, none is.
- **Without checks, reading by index is slower than on `main`,** by 10 or 24%, depending on where the code lies. It's the same in #392.
- **Reading by span is as fast in all.** It jumps between 0.27 and 0.34 from run to run, and the machine code of its loop is the same.
- **An adder beats `AddMany` here.** On the Mac, `AddMany` beats it with 1,000,000 items.
- **Zero C#'s own copy function moves one byte at a time on Windows.** In other runs with Windows' function, the longest `Add` on `main` took 3.4 ms, not 5.5, and arenaOS was about 6% faster on `main` and #392.

The games are the middle of 12 runs, each with DNA's functions in another order, with the shortest and the longest:

| Seconds to replay | `main` | #392 | #392, changed |
|---|---|---|---|
| ArenaOS | 9.24 (9.06–9.32) | 8.81 (8.68–8.91) | 8.76 (8.57–8.84) |
| PlanetOS | 3.29 (3.12–3.34) | 3.29 (3.15–3.35) | 3.30 (3.17–3.35) |

- **ArenaOS is about 5% faster than on `main`,** in #392 and with the changes, and faster in each of the 12 orders.
- **PlanetOS is as fast in all three.**

### Slow memory on Windows

Sometimes Windows gives a program memory whose pages push each other out of the L3 cache. Then only about 1 MB of it fits there, not 16, and random reads in a few megabytes take up to five times as long.

- **It isn't DNA.** In a small C program, random reads in 2 MB take 0.6 ns in good memory, and 2.9 in slow memory.
- **It comes and goes,** within half a minute or for hours. Every version has it at times, `main` too.
- **It depends on where an address is in 16 MB.** Once, when all places were tried, about 3 of the 16 MB were slow. So stacks that start close together there get it at once.

Getting a component of one of 100,000 entities shows it: that takes 24 ns in good memory, and more than 27 in slow memory. These runs were made while other programs were calm:

- **Spreading the stacks makes it rarer, but doesn't prevent it.** In runs that took turns, it came in 6 of 165 with them spread in older ways, and in 26 of 138 with the cure, whose stacks all start within 352 KB.
- **One evening, it came in 8 of 20 runs in `c6bdee58`'s way.** Getting a component took up to 54 ns then, and no other version was timed.
- **The newest versions hardly had it yet:** 2 of 265 runs on `main`, 4 of 263 in #392, and none of 261 with the changes.
- **Both places where #392's stacks start can be slow at once.** They're 8 MB apart. Another evening, trials at both were slow in 9 runs in a row, and so was `main`.
- **At its worst, getting a component took about 65 ns,** on `main` and in #392 at first. But both games took as long as usual in a run of the script while memory was often slow.
- **A small C program ended it for a while,** by taking 14 GB of memory and giving it back.
- **It may be rarer on other PCs.** None was tried.

### Still open on Windows

- **Step 5 makes the longest pause while making entities longer:** with the cure, it took 1.4 times as long as on `main`, and in #392 now, 0.88 times. A large block that grows is then often copied twice. With Windows' copy function, it took 0.93 ms, not 1.43.
- **A test of step 5 crashes in about 1 of 5 runs on Windows:** `LargeBlocksDontAllStartAtTheSamePlaceInAPage`. It allows 4 of 32 blocks at the same place, and there are 5 then. It reports a leak, because it stops before it frees them. The blocks themselves were always right.

## On a Mac

A MacBook Air (Apple M4, macOS 27.2) that was cool and did nothing else.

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
- **Two arrays, or a copy from one to the next, make no difference here.** On AMD, [two arrays do](#what-windows-answered).

How far this goes, with cases that the script times now too:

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
- **On a CPU with fast and slow cores,** Windows chooses which ones run the programs. To keep them on the fast ones, start the script in `cmd`, after `set TMP=C:\t` and `set MSBUILDDISABLENODEREUSE=1`, with `start /b /wait /affinity FF dotnet src/cs/scripts/TimeArrays.cs`, where `FF` is their mask. Its programs inherit that.
- **Compare a computer with itself,** one version with another.
- **On Windows, look at "Get a component of one of 100,000 entities" first.** If a version's highest number there is much higher than the lowest of them all, its arrays got [slow memory](#slow-memory-on-windows). Then run it again later.
