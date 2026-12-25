# Timing the arrays

This branch times arrays and entities before and after [#392](https://github.com/bottlenoselabs/dna/pull/392), and both games. It's only for that: don't merge it.

[The script](#running-it) times these now:

| Version | Commit | What it is |
|---|---|---|
| `main` | `a20e517b` | The newest one, which #392 starts from |
| #392 | `49a85c87` | The newest one: with steps 1 to 4 of [the cure](#the-cure), and a `Memory.Stack` for each thread |
| #392, spread over 16 MB | `c6bdee58` | The same with [what Windows needs](#what-the-cure-still-needs-on-windows), which isn't in #392 yet |

The tables on this page are of older ones:

| Version | Commit | What it is |
|---|---|---|
| `main` | `ecfed16b` | Where #392 starts from: a full `ArrayDynamic` moves its items to a larger block |
| #392 | `9250a0b6` | As it was at first: each `ArrayDynamic` reserves 2 GB of addresses and gets memory as it grows, so its items never move |
| #392 with the cure | `dfcf6db1` | Steps 1 to 5 of [the cure](#the-cure). #392 has steps 1 to 4 now, which are all that change an `ArrayDynamic` |
| The cure, 640 bytes only | `1e8400d4` | The same without step 2, to see how much that one does |
| The older cure | `249bc8e8` | What was timed [on Windows](#on-windows): it has 128 places, not the 89 of step 3. `da8cdcd1` is the same without step 2 |

The columns with "no checks" are builds without DNA's [checks](../../../../docs/02-making-a-game/07-logging.md#checks). Games usually keep them, so look at the other columns first.

## What's wrong with #392

Its first timings missed three things. The first is worse on AMD, where [two arrays are already too many](#what-windows-answered).

**Many arrays push each other out of the L1 cache:**

- A CPU decides by an address' last 12 to 14 bits where it keeps the memory in L1. It has room for only 8 to 12 pieces that agree in those bits.
- In #392, every array starts at the same place in its page. So when a loop uses more arrays than fit, each read throws out what another array needs next.
- Large blocks from the C library do the same, on a Mac and, from 1 MB on, [on Windows](#what-windows-answered): those of an `ArrayBounded`, of an entity table's columns, and on `main` of a large `ArrayDynamic`.

**Every array takes at least 64 KB.** So about 1,000 arrays of one item fill the default budget of 64 MB, and the game ends.

**On Windows, all arrays can get slow memory at once,** because they start at the same place in 16 MB. Random reads in a few megabytes then take up to 4.4 times as long as on `main`: see [slow memory](#slow-memory-on-windows).

### The cure

1. Each array starts 640 bytes further on in its page than the one before, and its first item is at the start of a cache line.
2. Each array also starts one page further on, inside its 2 GB. That's for the TLB, a CPU's small table of page addresses, which has places like L1's: see [why](#why). On AMD, it's for L1 too. One page is too little to avoid [slow memory](#slow-memory-on-windows) on Windows: see [the change](#what-the-cure-still-needs-on-windows).
3. After 89 arrays, both start over. That's a prime number, so of 32 arrays that are 8, 16 or 64 apart, as when a game goes over the same array of many things, at most 6 start at the same place in their page. L1 has room for those.
4. An array gets one page of memory at first, then as much again each time, but 1 MB at most. A destroyed one keeps up to 64 KB for the next, and only what the next one can use counts for the budget.
5. Each large block of the allocator starts 640 bytes further on too. That would be a pull request of its own, and on Windows it makes [the longest pause while making entities](#what-the-cure-still-needs-on-windows) longer.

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

It builds the three versions in temporary work trees with Zero C#, and times them in turns. That takes 15 to 30 minutes on a Mac, and took 26 on [a Windows PC](#on-windows) before it had the part for slow memory. The tables are in `artifacts/array-timings.md` too, until the next run replaces them.

| To time | Run |
|---|---|
| Everything quickly, to see whether it works | `dotnet src/cs/scripts/TimeArrays.cs 1` |
| Only the arrays and entities | `dotnet src/cs/scripts/TimeArrays.cs arrays` |
| Only the games | `dotnet src/cs/scripts/TimeArrays.cs games` |
| Only [slow memory](#slow-memory-on-windows), 20 runs of each | `dotnet src/cs/scripts/TimeArrays.cs slow` |
| With 10 layouts of the code, not 5 | `dotnet src/cs/scripts/TimeArrays.cs 10` |
| Another version | Any of these, with its commit in `versions`, in `TimeArrays.cs` |

- **If you timed an older version of this branch,** pull it and run it again. Tables without a column "spread over 16 MB" are from older ones.
- **On Windows, it ran only with [the older cure](#on-windows).** None of the three versions was timed there yet.
- **If something fails, look for `FAILED` in what it wrote.** The end of that step's log is below it.
- **If your user folder's name has a space,** set `NUGET_PACKAGES` to a folder without one. Zero C#'s linker may not find a file in a path with a space.
- **It can be silent for 5 minutes,** while a hot computer cools down.
- **If you stop it,** delete its `dna-` folder in the temporary folder, and run `git worktree prune`.
- `Program.cs` runs one case by its number, or all of them without one. The cases are in `TrialCases*.cs`, and `main` can't build the ones in files with `New` in their name.

## What Windows answered

A Mac couldn't answer these questions, because its CPU has other caches and its pages are larger. [A Windows PC](#on-windows) with an AMD Ryzen 5 3600 (Zen 2) did, with the older cure. An Intel CPU or a newer one from AMD may differ.

| Question | Answer |
|---|---|
| Are a few arrays enough to be slow in #392? | Yes. A loop through 6 at once takes 1.6 times as long as on `main`, and through 12, 7.8 times |
| What does step 2 of the cure do? | It's for many arrays: a read from one of 512 takes 1.6 ns with it, and 16 without. Up to 16 arrays, step 1 is enough, except in [slow memory](#slow-memory-on-windows) |
| Are 128 bytes between arrays enough, or must it be 640? | 128 are as good |
| Does step 3 hold with pages of 4 KB? | Not known yet, because it's newer than these timings. It holds if the cure's rows with "32 of the 512" and "those 32" take as long as "a random one of 32 arrays" |
| How dear is a new page? | About 300 ns in a small C program. With 256 items in a page, that's 1.2 ns for each: a third of an `Add` while its array grows |
| Do large blocks need the cure too? | Yes, from 1 MB on. A loop through 12 blocks of 1.2 MB at once takes 0.51 ns for each number, not 6.7 |

Another small C program shows why; neither is in this branch. It reads from arrays that are 2 GB apart, and each read waits for the one before:

| Nanoseconds for a read from one of | 2 arrays | 32 arrays | 80 arrays | 512 arrays |
|---|---|---|---|---|
| At the same place, as in #392 | 5.0 | 5.0 | 30 | 52 |
| Each 640 or 128 bytes further on, as in step 1 | 0.95 | 3.3 | 30 | 44 |
| Each one page further on, as in step 2 | 0.95 | 3.3 | 4.6 | 12 |
| Both | 0.95 | 0.95 | 2.6 | 4.8 |

- **Two arrays are already too many for AMD's L1.** It finds memory by a hash of address bits 12 to 27, says [a paper](https://misc0110.net/files/takeaway.pdf) (section 3.2). Arrays 2 GB apart agree in these. On Zen 5, whose hash [has more bits](https://doi.org/10.3929/ethz-c-000809158), it may take three.
- **[DNA's row with 2 arrays](#many-arrays-on-windows) hides that,** because its reads don't wait for each other.
- **With 80 arrays, a read misses the TLB too,** if they all use the same page of their 2 GB.
- **Windows' heap** puts blocks of less than 1 MB right after each other, so each starts at another place in its page.
- **Pages of 4 KB have only 16 starts, not 64.** Even so, the older cure reads from 512 arrays as fast as `main`.

## On Windows

A desktop PC with an AMD Ryzen 5 3600 and Windows 11 26H2.

- **These timings are of the older cure,** from this branch at `b69786bc`. `main` and #392 were the same then as now.
- **Each number is the middle of five layouts of the code,** with the lowest and the highest. A layout's number is the faster of its two runs.
- **Heat never slowed it,** and other programs used at most a tenth of the CPU.
- **The next tables show #392 and the cure at their best.** Their random reads in a few megabytes can be [much slower](#slow-memory-on-windows).

### Many arrays on Windows

| Nanoseconds | `main` | #392 | #392 with the older cure | The older cure, 640 bytes only |
|---|---|---|---|---|
| Read the first item of a random one of 2 arrays | 1.19 (1.19–1.20) | 1.22 (1.21–1.23) | 1.12 (1.12–1.12) | 1.12 (1.12–1.12) |
| `Add` to a random one of 32 arrays | 4.47 (4.33–7.98) | 7.75 (4.35–7.87) | 3.35 (2.89–5.14) | 3.36 (3.31–4.07) |
| Read the first item of a random one of 32 arrays | 1.20 (1.20–1.20) | 3.04 (3.03–3.05) | 1.13 (1.12–1.13) | 1.20 (1.20–1.21) |
| `Add` to a random one of 512 arrays | 5.11 (5.07–5.18) | 45.8 (17.4–47.1) | 9.53 (7.77–9.55) | 41.9 (40.4–43.4) |
| Read the first item of a random one of 512 arrays | 1.62 (1.62–1.64) | 16.7 (16.7–16.8) | 1.62 (1.62–1.63) | 16.1 (15.9–16.9) |
| 6 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.48 (0.48–0.49) | 0.77 (0.76–0.77) | 0.48 (0.48–0.49) | 0.48 (0.48–0.69) |
| 12 `ArrayDynamic`s of 10,000 numbers in step, each number | 0.50 (0.50–0.51) | 3.91 (3.91–3.91) | 0.50 (0.50–0.50) | 0.51 (0.51–0.57) |
| The 12 `ArrayDynamic`s in step, each from 128 bytes further on than the one before | – | 0.50 (0.50–0.51) | – | – |
| Read one `ArrayDynamic` and write the next, 1,000 items | 0.74 (0.73–0.77) | 0.74 (0.74–0.74) | 0.82 (0.81–0.82) | 0.85 (0.84–0.85) |
| Read one `ArrayDynamic` and write the next, from 128 bytes further on | – | 0.85 (0.85–0.86) | – | – |
| 6 `ArrayBounded`s of 10,000 numbers in step, each number | 0.49 (0.48–0.49) | 0.48 (0.48–0.48) | 0.49 (0.48–0.53) | – |
| 12 `ArrayBounded`s of 10,000 numbers in step, each number | 0.50 (0.50–0.52) | 0.50 (0.50–0.50) | 0.50 (0.50–0.51) | – |
| 12 `ArrayBounded`s of 300,000 numbers in step, each number | 6.71 (6.71–6.75) | 6.72 (6.70–6.72) | 0.51 (0.50–0.51) | – |
| 12 columns of 10,000 entities in step, each number | 0.50 (0.50–0.51) | 0.51 (0.51–0.51) | 0.51 (0.51–0.51) | – |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 1.17 (1.16–1.18) | 1.16 (1.15–3.40) | 1.03 (1.03–1.05) | – |
| The same, `ArrayBounded` | 1.16 (1.15–1.25) | 1.16 (1.15–1.16) | 1.16 (1.15–1.26) | – |

- **With the older cure, all of these rows but two are as fast as on `main`, or faster.** Adding to one of 512 arrays takes 1.9 times as long, and a copy from one array to the next 1.1 times.
- **Adding to one of many arrays changes from run to run,** not only from layout to layout. In more runs with 512 arrays, it took 6.1 ns (5.0–8.4) on `main`, and 9.3 (3.9–9.7) with it.

### Everything else on Windows

| Nanoseconds | `main` | #392 | #392 with the older cure | `main`, no checks | #392, no checks |
|---|---|---|---|---|---|
| The longest `Add` while an array grows to 1,000,000 items | 5,636,500 (5,580,900–5,659,000) | 17,300 (15,500–24,800) | 19,200 (15,600–21,000) | 5,325,600 (5,273,300–5,343,100) | 17,700 (11,400–21,100) |
| `Add` while it grows to 1,000,000 items | 15.5 (15.4–15.7) | 3.66 (3.65–3.68) | 3.81 (3.79–3.93) | 13.8 (13.7–13.8) | 3.48 (3.47–3.49) |
| `Add` with room, 1,000 items | 2.20 (2.20–2.21) | 1.21 (0.97–1.21) | 1.21 (0.97–1.21) | 2.07 (2.05–2.07) | 0.75 (0.74–0.75) |
| `Add` with room, 1,000,000 items, once | 4.15 (3.78–4.26) | 3.30 (3.29–3.34) | 3.28 (3.18–3.36) | 3.77 (3.77–3.79) | 3.16 (3.07–3.29) |
| `Add` with room, 1,000,000 items, ten times | 3.44 (3.11–3.67) | 1.28 (1.27–2.13) | 1.30 (1.29–2.13) | 3.65 (3.56–3.70) | 2.02 (2.00–2.04) |
| Make an array, add 16 items and destroy it | 1,460 (1,440–1,480) | 227 (222–228) | 209 (206–214) | 806 (789–816) | 109 (106–111) |
| Read by index, 1,000 items | 1.21 (1.21–1.22) | 0.75 (0.74–0.79) | 0.76 (0.74–0.78) | 0.59 (0.59–0.59) | 0.73 (0.65–0.74) |
| Read by span, 1,000 items | 0.27 (0.27–0.28) | 0.27 (0.27–0.35) | 0.27 (0.26–0.35) | 0.27 (0.26–0.27) | 0.27 (0.26–0.33) |
| Read a new array of 1,000,000 items in a random order, once | 7.78 (7.31–8.00) | 7.44 (7.38–7.72) | 7.80 (7.66–8.08) | 7.21 (7.05–7.35) | 6.66 (6.47–6.76) |
| The same, ten times | 6.36 (6.17–6.59) | 6.54 (6.34–6.73) | 7.03 (6.71–7.21) | 6.12 (5.91–6.19) | 5.79 (5.53–5.82) |
| Get a component of one of 10,000 entities | 18.2 (17.7–19.6) | 18.3 (17.8–18.7) | 17.8 (17.6–19.5) | 15.6 (15.6–15.7) | 14.6 (14.6–14.6) |
| Get a component of one of 100,000 entities | 23.9 (23.8–23.9) | 24.1 (23.6–24.6) | 24.4 (23.8–24.7) | 20.1 (20.0–20.2) | 19.9 (19.5–20.6) |
| Make an entity | 306 (303–311) | 250 (244–255) | 263 (258–270) | 241 (235–243) | 209 (204–211) |
| Destroy an entity | 79.7 (77.0–85.1) | 76.9 (75.6–80.9) | 76.1 (75.2–87.5) | 70.0 (67.1–79.8) | 69.9 (67.8–83.6) |
| Replace an entity, one of 100,000 | 394 (388–406) | 371 (363–379) | 350 (339–359) | 312 (307–318) | 321 (308–326) |
| Add and remove a tag | 329 (316–346) | 308 (295–422) | 316 (299–391) | 275 (270–371) | 269 (257–280) |
| Loop over entities | 1.34 (1.30–1.35) | 1.34 (1.31–1.34) | 1.34 (1.34–1.35) | 1.34 (1.30–1.35) | 1.34 (1.34–1.35) |
| The longest pause while making 100,000 entities | 1,024,300 (1,014,500–1,034,300) | 894,300 (821,700–903,400) | 1,551,300 (1,532,600–1,582,200) | 992,100 (981,800–1,010,000) | 888,300 (867,200–916,200) |
| Add with an adder, 1,000 items | – | 0.50 (0.49–0.50) | 0.50 (0.50–0.50) | – | 0.50 (0.49–0.50) |
| Add with an adder, 1,000,000 items | – | 0.66 (0.64–0.71) | 0.74 (0.70–0.87) | – | 0.65 (0.63–0.69) |
| `AddMany`, 1,000 items | – | 0.67 (0.67–0.69) | 0.65 (0.65–0.66) | – | 0.67 (0.67–0.68) |
| `AddMany`, 1,000,000 items | – | 1.08 (1.02–1.98) | 1.17 (1.14–1.36) | – | 1.08 (1.03–1.18) |
| Make an array on a shared stack, add 16 items and destroy it | – | 61.1 (58.8–62.5) | 47.8 (46.9–49.5) | – | 24.4 (24.4–24.9) |
| The same with an adder | – | 55.0 (54.4–56.6) | 41.5 (41.3–43.7) | – | 21.8 (21.3–26.2) |
| `Add` with room, above an array of 400 KB, 1,000 items | – | 1.21 (0.97–1.22) | 1.21 (0.97–1.23) | – | 0.74 (0.74–0.75) |
| Read by index there | – | 0.76 (0.73–0.78) | 0.74 (0.73–0.82) | – | 0.73 (0.65–0.74) |
| Read a new array of 1,000,000 items in a random order, on a stack that's kept | – | 7.51 (7.29–7.73) | 7.93 (7.76–8.28) | – | 6.61 (6.30–6.80) |
| `Add` with room there, 1,000,000 items | – | 2.69 (2.31–3.05) | 2.78 (2.58–2.95) | – | 3.21 (2.99–3.47) |

- **Of these rows, only reading by index without checks is slower in #392.** [On the Mac](#everything-else), others are, such as the first random reads of a new array, and `Add` with room for 1,000,000 items.
- **An adder beats `AddMany` here.** On the Mac, `AddMany` beats it with 1,000,000 items.
- **Zero C#'s own copy function moves one byte at a time on Windows.** In other runs with Windows' function, the longest `Add` on `main` took 3.4 ms, not 5.5, and arenaOS was about 5% faster on `main` and #392.

The games are the middle of five runs, with the shortest and the longest. The differences are no larger than those ranges, but arenaOS takes 3% fewer CPU cycles in #392. Both games took as long in an earlier run of the script, while memory was often [slow](#slow-memory-on-windows):

| Seconds to replay | `main` | #392 | #392 with the older cure |
|---|---|---|---|
| ArenaOS | 9.04 (9.01–9.12) | 8.92 (8.80–9.12) | 9.08 (8.89–9.15) |
| PlanetOS | 3.28 (3.26–3.34) | 3.30 (3.13–3.36) | 3.26 (3.08–3.31) |

### Slow memory on Windows

Which memory Windows gives depends on where its address is in 16 MB. At one or more of those places, it can be slow: only about 1 MB of it fits in the L3 cache of 16 MB, because its pages push each other out.

All of #392's arrays start at the same place, so all of them get slow memory when that's a slow one. The cure moves them too little.

[The changes below](#what-the-cure-still-needs-on-windows) spread them. About 1 array in 10 still starts at a slow place, but none in these rows does. This table isn't from the script: each number is the middle of six runs, with one layout of the code:

| Nanoseconds, in slow memory | `main` | #392 | #392 with the older cure | The older cure with the changes |
|---|---|---|---|---|
| Get a component of one of 100,000 entities | 23.9 (23.9–24.1) | 60.7 (59.8–61.5) | 53.3 (50.2–57.0) | 23.8 (23.7–24.1) |
| Destroy an entity | 81.0 (77.4–82.8) | 126 (98–142) | 121 (92–126) | 82.1 (81.2–83.1) |
| Add and remove a tag | 356 (354–365) | 426 (390–439) | 413 (366–434) | 314 (306–320) |
| Read a random one of 30,000 items of 64 bytes, `ArrayDynamic` | 1.18 (1.17–1.31) | 5.23 (4.87–5.27) | 4.07 (3.19–4.25) | 1.03 (1.02–1.16) |

- **It's common on this PC.** Getting one of 100,000 entities was slow in 43 of 59 runs of #392 in one evening. On `main`, the first 48 runs were fast, and 10 of the last 11 slow.
- **More than one place can be slow at once.** In those last runs, a trial that started the cure's arrays 8 MB further on was slow too. So arrays need many places, not one other.
- **It's probably rarer on other PCs, but none was tried.** It depends on the addresses that Windows gives #392's arrays, and only some places in 16 MB are slow.
- **A small C program stopped it for about an hour,** by taking 14 GB of memory and giving it back. The script's tables above were timed right after that, so they hardly show it.
- **It isn't DNA.** In another C program, random reads in 2 MB take 0.6 ns, and 2.9 if the 2 MB start where #392's arrays did, 64 KB before a multiple of 16 MB.

### What the cure still needs on Windows

`c6bdee58` has both of these changes, for #392's newest version. This is how they looked for the older cure, and they were timed only here. It passes the tests of `Dna.Runtime.Memory` and `Dna.Runtime.Collections`, except for the one at the end of this section and one that has changed since:

```diff
+    private const int StartPages = 4096;
+    private const int PagesBetweenStarts = 2531;

-    ReservedBytes - ((long)StartCount * CpuMemoryInfo.Current.PageSize)
+    ReservedBytes - ((long)StartPages * CpuMemoryInfo.Current.PageSize)

-    address += start * pageBytes;
+    address += (long)(start * PagesBetweenStarts % StartPages) * pageBytes;

-    var after = (long)MemoryAllocatorFunctions.AlignUp((nuint)Math.Max(sizeBytes, grown), (nuint)StepBytes);
+    long after;
     unsafe
     {
         var address = (byte*)Unsafe.AsPointer(ref stack);
+        after = Math.Min(MemoryAllocatorFunctions.AlignUp(address + Math.Max(sizeBytes, grown), (nuint)StepBytes) - address, LargestBytes);
```

- **Step 2 starts each array somewhere else in 16 MB,** not one page further on. That's 4,096 pages here. On a Mac, they're 64 MB, so an array gets at most 1,984 MB there.
- **Neighbors start far apart,** and because 2,531 is odd, the TLB still keeps 128 arrays apart. AMD's L1 keeps fewer apart: by its hash, about a third of 128 arrays share a place with another.
- **With 2,623 instead, none would.** But destroying an entity took 6% longer with it, in 8 runs of each. The other 19 rows took as long, but none of them uses 33 to 128 arrays, where it could help.
- **`GrowTo` ends an array's memory at a multiple of 64 KB of addresses,** each time the array grows. In the cure, the end moves with the start, into the middle of 64 KB.
- **Without this change to `GrowTo`,** reading 1,000,000 items in a random order is 4 to 13% slower than in #392, while memory is good.
- **With both changes, no row for arrays and entities got slower than with the cure alone,** in at least 8 runs of each, in slow memory and with one layout of the code. The games weren't timed with them.
- **A copy from one array to the next** is as fast as on `main` again.
- **The new cure probably needs both changes too.** Its 89 places are all within 352 KB, so one slow place can still slow every array. And its `Commit` ends the memory where `GrowTo` did. That wasn't tried yet.

Still open:

- **Step 5 makes the longest pause while making entities 1.5 times as long as on `main`,** and 1.7 times as long as in #392. A large block that grows is then often copied twice.
- **In other runs,** that pause took 1.43 ms with the cure, 0.83 without step 5, and 0.93 with Windows' copy function.
- **One of the cure's tests sometimes crashes on Windows:** `LargeBlocksDontAllStartAtTheSamePlaceInAPage`, in about 1 of 10 runs. It allows 4 of 32 blocks at the same place, and there are 5 then. It reports a leak, because it stops before it frees them. The blocks themselves were always right.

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
- **Two arrays, or a copy from one to the next, make no difference here.** On AMD, [both do](#many-arrays-on-windows).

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
- **On Windows, look at "Get a component of one of 100,000 entities" first.** If a version's highest number there is much higher than the lowest of them all, its arrays got [slow memory](#slow-memory-on-windows).
