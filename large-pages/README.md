# Larger pages of memory

This branch only tries whether larger pages of memory make DNA faster: don't merge it. **DNA stays as it is:** pages of 64 KB cost more than they win [on Windows](#on-windows), and those of 2 MB weren't timed.

- **An operating system gives memory in pages:** of 4 KB on Windows, and 16 KB on a Mac. A CPU remembers where the pages are that it used last. A read from any other page takes longer, because it has to find that page first.
- **Windows has larger pages too, and this tries two sizes.** 64 KB is a hint that any program may give. 2 MB needs a right that nobody has by default.
- **macOS refuses larger pages,** so only Windows can say whether they help.

## What to run on Windows

[Running it](../src/cs/benchmarks/Storage/TIMINGS.md#running-it) says what the computer needs, and what to do if something fails. Restart it first and close other programs: the longer Windows runs, the fewer large pages it can give.

1. **Time the pages.** From the repository's root, run this twice. It writes `windows-x64-1.md` and `windows-x64-2.md` in `large-pages`:

   ```
   dotnet run large-pages/LargePages.cs
   ```

2. **Time DNA.** Make the folder `C:\t`, then run this in PowerShell. It writes `large-pages/windows-dna.md`. Last time, with five builds instead of three, it took about 40 minutes:

   ```
   $env:TMP = 'C:\t'; $env:MSBUILDDISABLENODEREUSE = 1; dotnet src/cs/scripts/TimeArrays.cs
   ```

   It times [#392 with four changes](../src/cs/benchmarks/Storage/TIMINGS.md#what-392-should-change-for-windows) as it is, the same with the hint, and the same with 64 MB reserved for each array.

3. **Time pages of 2 MB,** if you have Windows Pro. Windows Home has no `secpol.msc`, so leave this step out there. Change the setting yourself, not with an agent.
   - Open `secpol.msc`, go to Local Policies, User Rights Assignment, "Lock pages in memory", and add your account.
   - Restart the computer.
   - Open a terminal as administrator. An ordinary one doesn't get the right if your account is an administrator's.
   - Try step 1 with `-- --quick` at its end. That takes seconds and saves nothing. Its first lines say whether it has the right, and whether Windows gives pages of 2 MB.
   - If they do, do step 1 again. It writes `windows-x64-2mb-1.md` and `windows-x64-2mb-2.md` this time.
   - **Take your account out of that list again, and restart.** A program with this right can keep memory that Windows can't take back.
4. **Commit the files** in `large-pages`, and push them to this branch.

## What the numbers decide

These limits were set before anything was timed on Windows. Only trust a difference in the program's tables if both runs have it.

| Look at | If | Then |
|---|---|---|
| `windows-dna.md` | "`Add` while it grows to 1,000,000 items" is at least 10% faster with the hint, and no other row is more than 5% slower with ranges that don't overlap | DNA gives the hint on Windows |
| "Slow memory", in all files | At least 1 in 20 places or runs is slow with 4 KB, and at most 1 in 100 with 64 KB | The same, even if nothing is faster. If none is slow, this stays open: memory was good |
| "Reads of an array", in `windows-x64-2mb-1.md` | *Look up* in 32 MB and more is at least 20% faster with 2 MB | A game can ask for them for one large stack. It has to work without them too, because players don't have the right |
| `windows-dna.md` | Making an array that needs a new stack, or reading from one of 4,096, is at least 20% faster if each reserves 64 MB, and no other row is slower as above | DNA reserves less than 2 GB for each array |

Otherwise, DNA stays as it is.

- **The column with the hint counts only if Windows follows it.** "What the operating system gives" says so for the older `VirtualAlloc`, which DNA uses. One write has to bring all 16 pieces of 4 KB, and nothing there may be refused.
- **The hint can change only some rows:** those with 1,000,000 items, with `ArrayDynamic`s of 64-byte items, and with entities. A small array stays in the 4 KB that it starts with, or in the rest of that piece of 64 KB.
- **`ArrayBounded` and most of an entity's data don't get the hint,** because they aren't on a stack.

## On Windows

A desktop PC with an AMD Ryzen 5 3600 and Windows 11 Home 26H2, cool and with little else running. It had run for 88 hours and wasn't restarted first. Windows still followed the hint in both runs of the program ([1](windows-x64-1.md), [2](windows-x64-2.md)).

**DNA stays as it is,** because [its timings](windows-dna.md) meet none of the limits:

| Tried | Result | Limit |
|---|---|---|
| The hint | `Add` while an array grows to 1,000,000 items is 15% faster: 2.91 ns, not 3.42. But the longest `Add` takes 49 µs, not 18 | No row more than 5% slower |
| The hint, against slow memory | Reading from an `ArrayDynamic` of 64-byte items was slow in 10 of 20 runs with the hint, and in 6 without | At most 1 in 100 |
| 64 MB for each array | Reading from one of 4,096 is 17% faster: 14.2 ns, not 17.1. It's 17% in a second run too. Making an array that needs a new stack takes as long as with 2 GB | At least 20% faster |
| Pages of 2 MB | Not timed: Windows Home has no setting for the right | |

Both games take as long with the hint or 64 MB as without.

This is why the hint isn't for DNA. All but the last are from small C programs and trials that aren't in this branch:

- **Windows follows it only while it has free memory that isn't cache.** This PC had none during builds, nor after copying a file of 8 GB. Then `Add` while an array grows to 1,000,000 items takes twice as long with it: 10.2 ns, not 5.2.
- **It's slow where DNA takes a piece of 64 KB in parts,** as each new stack does when it grows past its first page. Each further page of that piece takes 5.4 µs, not 0.7. Making an array of 1,000 items on a new stack takes 30 µs, not 11.
- **That also makes the longest `Add` longer,** because `Destroy` gives back all but a stack's first 64 KB, which cuts a piece in two.
- **Giving back only whole pieces cures that, and nothing else.** In a trial, the longest `Add` took 16 µs, and 15 without the hint. The hint would probably meet its limit then, but the first two points stay.
- **Reads of an array win little.** Random ones in 1 MB are 4 to 11% faster. From 2 MB on, the only difference that's bold in both runs is 1%.

About 64 MB for each array:

- **An `Add` to one of 4,096 is faster too,** by 40%, and by 28% in the second run. No limit asks for it, and its times jump from run to run.
- **Getting a component only looks 28% faster:** in good memory, it takes 24 ns with both.
- **It doesn't prevent slow memory,** though the timed `ArrayDynamic` never got any with it. What matters is [where an array lies within 16 MB](../src/cs/benchmarks/Storage/TIMINGS.md#slow-memory-on-windows). Where that one lies with 2 GB, 7 of 48 runs of a C program were slow, 3 with 64 MB. Elsewhere, 7 of 720 were.
- **Pages that lie far apart are slow to find, as [on a Mac](#on-a-mac):** a read from one of 4,096 pages takes 59–60 ns if they're 2 GB apart, 51–52 at 64 MB, and 4.7–4.8 next to each other. Each read waits for the one before.

## On a Mac

A MacBook Air (Apple M4) with macOS 27.2.1, cool and with a load of 2 to 3. Each program ran twice: [for ARM](macos-arm64-2.md), with pages of 16 KB, and [for Intel](macos-x64-2.md), with pages of 4 KB on the same CPU.

- **macOS refuses pages of 2 MB** to both.
- **New memory in smaller pages is slower:** 16 MB take 4,096 page faults, not 1,024. Part of the difference is that macOS translates the program for Intel. Writing the same memory again is 25% slower there.

  | Nanoseconds for each item of 16 bytes | Pages of 16 KB | Pages of 4 KB |
  |---|---|---|
  | New memory, 16 MB | 0.84–0.89 | 2.6–2.7 |
  | An array that grows to 1,000,000 items | 1.1 | 3.6–3.7 |

- **Pages that lie far apart are slower to find,** because each needs page tables of its own:

  | One of 4,096 lines | Nanoseconds, if each read waits for the one before |
  |---|---|
  | All next to each other | 5.4–5.8 |
  | Each on a page of its own, next to each other | 13–14 |
  | The same, 64 MB apart | 21 |
  | The same, 2 GB apart | 27 |

- **DNA is a little faster if each array reserves 64 MB, not 2 GB.** Making one that needs a new stack takes 2.8 µs, not 4.2, and reading from one of 4,096 takes 1.75 ns, not 1.93. With 1,024 arrays, and while an array grows, there's no difference.
