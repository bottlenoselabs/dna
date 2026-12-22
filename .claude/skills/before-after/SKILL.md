---
name: before-after
description: Make images of a game before and after a change, from main and from this branch, replaying the same recording. Use for a pull request that changes the Ui or what's drawn, or when the person wants to see what a visual change did.
argument-hint: "[game]"
---

# Images before and after

The examples use arenaOS. For another game, change `games/ArenaOS` and `Games.ArenaOS`.

1. **Build `main` in a temporary worktree,** in a new folder outside the repository, called `<temp>` here:

   ```bash
   git fetch origin
   git worktree add --detach <temp>/main origin/main
   ```

2. **Cook and build the game** in both `<temp>/main` and this branch, from each one's root:

   ```bash
   dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/games/ArenaOS
   dotnet build src/cs/games/ArenaOS -c Release -p:IsZeroCSharp=true
   ```

3. **Get a recording** that shows the change.
   - Write one by hand for simple input: a `Time` line for each frame, for at least 60 frames, and events such as `10 KeyDown F1`, which opens the editor. See `docs/02-making-a-game/02-input.md`.
   - For anything else, ask the person to play with `--record-input`.
   - Take the `State` lines out of a copy if the branch changes the game's state. Otherwise the replay stops at the first frame that differs.
4. **Replay it in both,** with a different image folder for each:

   ```bash
   artifacts/zero-cs/bin/Games.ArenaOS/release/Games.ArenaOS --no-window --replay-input <temp>/recording.txt --image-folder <temp>/after --image-interval 60
   ```

   This writes every 60th frame. Lower the interval to catch a change between them.

5. **Look at the images** of the same frames yourself. Check that they show the problem and the solution, and that nothing else changed. If they're the same, the recording doesn't show the change.
6. **Take the worktree away** with `git worktree remove <temp>/main`. Keep the images until the pull request has them.

Give the person the images' full paths, and say which frame they show.
