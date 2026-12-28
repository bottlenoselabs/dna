---
name: review-handbook
description: Review a change against DNA's handbook, citing the number of each guideline it breaks. Use before opening a pull request, or when asked whether a change follows the handbook. It changes nothing.
argument-hint: "[commit or branch]"
---

# Review a change against the handbook

Review with fresh eyes: if you wrote the change, start a subagent and have it follow this skill instead. Give it the commit, not your opinion of it.

The handbook is `docs/03-working-on-dna/02-handbook.md`. Read it first.

Change nothing: no edits, commits, pushes or comments on GitHub. Use the shell only to read, such as `git diff` and `git log`. Don't build or run tests.

1. Read `git diff origin/main...<commit>` and the messages of its commits. Without a commit, use `HEAD`. Check the commits against WORK-1, WORK-4 and WORK-6.
2. Read the files around the change, not only the diff. Whether a name, a layout or a pattern fits depends on the code next to it (CODE-14). Your tools for files see only what's checked out, so for another commit use `git show "<commit>:<path>"` and `git grep <pattern> <commit>`.
3. Check the guidelines that the compiler can't. It already finds what `docs/03-working-on-dna/03-compiler-rules.md` lists, so leave that out. Look hardest at:
   - **More than is needed:** code nothing uses, options nobody asked for, something general where something simple does (DESIGN-3).
   - **Data and garbage:** how data is laid out, what each frame costs, fields that are zero on most entities, long work on one core that could be split (DESIGN-1, DESIGN-2, DESIGN-5, DESIGN-6, DESIGN-23).
   - **The same game from the same input:** time, order, randomness and maths (DESIGN-7).
   - **The API:** names, order of parameters, results, what `default` means (API-1 to API-12).
   - **Native calls:** a size that isn't checked before a pointer is given (SECURITY-1).
   - **Tests:** a fix without the test that would have found it, or a test that waits or checks that something was quick (DESIGN-15, TEST-10).
   - **Docs:** a page that the change makes wrong, and sentences that needn't be there (DOCS-1 to DOCS-9).
4. Check each finding against the code again before you report it. Leave out what you can't point to.

Report the most important first. For each one, give:

- the guideline's number, or "bug" if it's a mistake that no guideline covers, and the file and line,
- what's wrong, in a sentence or two,
- the smallest change that fixes it.

Say apart from those what's a matter of taste, and which guideline seems wrong or unclear, if one does. If nothing is wrong, say so in one line. Don't praise, and don't sum up the change.
