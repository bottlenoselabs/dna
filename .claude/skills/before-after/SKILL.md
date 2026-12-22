---
name: before-after
description: Make images of a game before and after a change, from main and from this branch, replaying the same recording. Use for a pull request that changes the Ui or what's drawn, or when the person wants to see what a visual change did.
argument-hint: "[game]"
---

# Images before and after

1. **Get a recording** that shows the change.
   - Write one by hand for simple input: a `Time` line for each frame, for at least 60 frames, and events such as `10 KeyDown F1`, which opens the editor. See `docs/02-making-a-game/02-input.md`.
   - For anything else, ask the person to play with `--record-input`.
2. **Replay it on `main` and on this branch,** from the repository's root, with a new folder outside the repository for the images:

   ```bash
   dotnet src/cs/scripts/CompareImages.cs games/ArenaOS <recording> <folder>
   ```

   It builds the commit of `main` that the branch started from, and the branch, both without the commit in their version. It says which images differ. It writes every 60th frame. Add a smaller interval at the end to catch a change between them.
3. **Look at the images that differ** yourself. Check that they show the problem and the solution, and that nothing else changed. If they're all the same, the recording doesn't show the change.

Give the person the images' full paths, and say which frame they show.
