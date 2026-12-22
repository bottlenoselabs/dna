---
name: measure
description: Measure a game's performance budgets, or compare the speed of this branch with main, so that the numbers can be trusted. Use when the person asks to measure, re-measure, time or profile a game, or when a pull request says that something is faster or slower.
argument-hint: "[game]"
---

# Measure a game

Follow TEST-7 to TEST-9, and the "Measuring it" part of the game's page: `docs/03-working-on-dna/05-planetos.md` or `06-arenaos.md`.

1. **Check that the computer is calm,** before and after every run:

   ```bash
   notifyutil -g com.apple.system.thermalpressurelevel
   uptime
   ```

   - The thermal level should be 0. The load average should be near what the game's page was measured with.
   - If it's busy, say so and ask whether to wait. Don't stop programs that you didn't start.
   - Run nothing else meanwhile: no builds, tests or agents.
2. **Build with Zero C# in Release** (DESIGN-10). To compare, build `main` in a temporary worktree, as the `before-after` skill does.
3. **Replay the same recording,** at least three times for each build, in turns, and rest between runs:

   ```bash
   taskpolicy -a <game> --no-window --replay-input <recording> --hard-budgets
   ```

   A passing run logs nothing, and a block over its budget is an error.
4. **To get every block's share,** log it for each block in `Profiler.CountBlocksOverHardBudgets`, the same way in both builds. Never commit that.
5. **Report** a table of block, budget and share, with the lowest and highest of the runs. Add the computer, the thermal level, the load average, the recording and how many frames it has.

A difference that's smaller than the spread between runs isn't a difference. If a block is over its budget, check whether it is on `main` too. Change the numbers on the game's page only when the person asks for a re-measure.
