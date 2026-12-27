---
name: pull-request
description: Get a branch ready, test it and open its pull request the way DNA does. Use when the person asks to open, submit or prepare a pull request, or to update the one that's open.
---

# Open a pull request

Push and open it only when the person asked for that. If they asked to prepare it, stop before step 7.

1. **Commit, then rebase.** Run `git fetch origin` and `git rebase origin/main`. Check the commits against WORK-4 and WORK-6:

   ```bash
   git log origin/main.. --format='%h %G? %an <%ae> %cn <%ce> %s%n%b'
   ```

2. **Test it** as TEST-1 and TEST-6 say. If shaders or the GPU changed, cook first (TEST-4).
3. **Have it reviewed while the tests run.** Start a subagent that follows the `review-handbook` skill, and give it the commit. Fix what it's right about, and say what you didn't fix and why.
4. **If the change has tests,** start a subagent that follows the `break-tests` skill when the other tests are done, and give it the commit. If your tool can start it in a Git worktree of its own, do that. Add tests for what it broke without a test noticing.
5. **Write the description** in a file outside the repository, from `.github/pull_request_template.md`, as WORK-3 says.
   - If what's drawn changed, make the images with the `before-after` skill.
   - If a budget or speed is part of it, use the `measure` skill.
   - Say what wasn't tested.
   - If the pull request is already open, rewrite its description for what it is now. Don't add to it.
   - Write like this example:

     ```markdown
     ## Problem

     When adding to a full `ArrayDynamic`, its elements move around in memory. This causes two issues:
     1. A `ref` or span from an `ArrayDynamic` can point to the wrong memory.
     2. A new larger block of memory is allocated and the elements are copied into it, which can be slow.

     ## Solution

     - Reserve virtual memory so elements don't need to move. 2 GB by default. This is not the same as committing memory: pages are committed as the array grows.
     - Remove `Capacity` and `Reserve`. Breaking change.
     ```
6. **Commit the fixes,** check the commits again as in step 1, and test again. If you don't, say which results are from before.
7. **Push and open it.** After a rebase, push with `--force-with-lease`, and only to this pull request's own branch.

   ```bash
   git push -u origin HEAD
   gh pr create --title "<title>" --body-file <file> --attach <image>
   ```

   If it's already open, use `gh pr edit` with the same options instead. The title follows WORK-6 and says what the change does, such as "feat(engine2d): scroll each layer at its own speed".
8. **Watch CI** in the background, with `gh pr checks --watch`. It checks WORK-4 and WORK-6 too. If a job fails, read its log before you change anything.

Then give the person the link, what wasn't tested, and any open questions. Never merge it.
