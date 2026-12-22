---
name: measure
description: Measure a game's performance budgets, or compare the speed of this branch with main, so that the numbers can be trusted. Use when the person asks to measure, re-measure, time or profile a game, or when a pull request says that something is faster or slower.
argument-hint: "[game]"
---

# Measure a game

Follow TEST-7 to TEST-9, and the "Measuring it" part of the game's page: `docs/03-working-on-dna/05-planetos.md` or `06-arenaos.md`.

1. **Check that the computer is calm,** with `uptime`. The load average should be near what the game's page was measured with.
   - If it's busy, say so and ask whether to wait. Don't stop programs that you didn't start.
   - Run nothing else meanwhile: no builds, tests or agents.
2. **Replay the recording,** from the repository's root. Add `--main` to compare this branch with the commit of `main` that it started from:

   ```bash
   dotnet src/cs/scripts/MeasureGame.cs games/PlanetOS <recording> --main
   ```

   It builds with Zero C#, replays three times in turns, rests before each run until the thermal level is 0, and writes a table of each block's budget and share. If the branch changes the game's state, take the `State` lines out of a copy of the recording.
3. **Report** the table, with the computer, the thermal levels, the load averages, the recording and how many frames it has.

A difference that's smaller than the spread between runs isn't a difference. If a block is over its budget, check whether it is on `main` too. Change the numbers on the game's page only when the person asks for a re-measure.
