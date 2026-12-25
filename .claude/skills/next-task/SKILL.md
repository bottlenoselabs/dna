---
name: next-task
description: Start the next piece of work from the newest main, usually after a pull request was merged. Use when the person says that one is merged, such as "merged, start on particles", or asks what's next.
argument-hint: "[what to start on]"
---

# Start the next task

1. **If the person says that a pull request is merged, check it,** with `gh pr view <number> --json state,headRefName`. If it isn't, say so and stop.
2. **Check that nothing is left behind,** with `git status --short`. Ask what to do with changes that aren't committed.
3. **Know what's next.** If the person named nothing, read the roadmap, the open pull requests, and the issues worth most:

   ```bash
   gh issue list --label "value: high" --limit 200 --json number,title,labels
   ```

   Recommend one thing and say why. Wait for their answer. Choose in this order:
   - The lowest layer: `Dna.Runtime`, then DNA Framework, then DNA Engine. A game's work goes where the roadmap puts it.
   - The roadmap's order, then the smallest `size:`. Split an XL before you start it.

   Read the issue and its comments first. Something else may have to come before it, or an open pull request may do it already.
4. **Branch from the newest `main`.** Another worktree can have `main` checked out, so don't switch to it:

   ```bash
   git fetch --prune origin
   git switch --no-track -c <new-branch> origin/main
   ```

5. **If a branch was merged, offer to delete it,** with `git branch -d`. Never use `-D`: if `-d` refuses, say why.
6. **Start on it.**
   - Read its line in `docs/01-start-here/02-roadmap.md`, and its issue or page.
   - If work starts, is done or changes order, the roadmap changes with this pull request (DOCS-8).

One pull request is about one thing (WORK-1). For a design that isn't settled, show it before writing the code.
