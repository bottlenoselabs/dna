---
name: test-breaking
description: Break a change on purpose, one way at a time, to find what its tests don't notice. Use after a change to code that has tests, before opening its pull request, or when asked how good the tests are.
argument-hint: "[commit]"
---

# Break the code on purpose

Work only in a Git worktree made for this, and never commit or push. If you weren't started in one, make it in a new folder outside the repository, and take it away at the end with `git worktree remove`:

```bash
git worktree add --detach <temp>/broken <commit>
```

1. **Go to the commit** you were given, with `git switch --detach <commit>`, if the worktree isn't at it. If you weren't given one, stop and ask for it: what isn't committed isn't in the worktree.
2. **Read the change,** with `git diff origin/main...HEAD`, and find the tests that cover it.
3. **Run those tests first,** as TEST-1 in `docs/03-working-on-dna/02-handbook.md` says, with `--filter-class`. Cook the assets if they need them (TEST-4). If a test fails before you broke anything, stop and report that.
4. **Choose 3 to 15 breaks,** depending on the size of the change. Each is a mistake that a person could make:
   - a limit that's off by one, or a condition that's turned around,
   - a step that's left out, or done in the wrong order,
   - state that isn't cleared, or memory that isn't freed,
   - an error that's ignored, or an empty, full or `default` value that isn't handled.

   Break only code that the change added or changed, never the tests.
5. **For each break,** edit the code and run the same tests, one break in each shell call. Then undo it with `git restore <file>`, and check that `git status --short` shows no changes to the code before the next one.
   - A break that doesn't compile doesn't count. Choose another.
   - Build first, then give the tests a time limit, from `src/cs`:

     ```bash
     dotnet build tests/Dna.Framework.Tests
     timeout -k 5 60 dotnet test --project tests/Dna.Framework.Tests --no-build --filter-class "*MemoryTests"
     ```

   - Go by the exit code, not by how many tests failed. 124 means that it hung, and 134 that a failed check ended the tests. Both count as noticed, but say which it was.
   - After a crash, the test's name is in the stack trace. After a hang, run the likely test alone with `--filter-method` to be sure.
6. **For each break that no test noticed,** run all of that test project's tests with it, before you say so. Cook the assets first, and run the project once without a break to compare with. Then decide whether it changes what a game does. If it changes only speed, or nothing, say that instead.

Report:

- how many breaks you made, and how many were noticed,
- for each one that wasn't: the file and line, what you changed, what goes wrong in a game, and the test that would notice it,
- the breaks that were noticed, in a line each, with the test that failed.

Don't write the missing tests. Say what you couldn't break, such as code that needs a GPU or a window.
