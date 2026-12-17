# Instructions for AI tools

Read [CONTRIBUTING.md](CONTRIBUTING.md) first: it explains the layout, how the build works, and how to test a change.

- **Building:** always build with `CI=true dotnet build`, from `src/cs`. Without `CI=true`, problems are only warnings, and CI fails on them later. Run `dotnet test` without it.
- **Testing:** while you work, run only the tests for what you change. Run all of them in Debug and Release before a push. See [Testing](CONTRIBUTING.md#testing).
- **Comments:** write none, not even XML documentation. See [Code style rules](CONTRIBUTING.md#code-style-rules).
- **Code style:** the build enforces it. Fix the code, and don't suppress a rule to get the build to pass. For a new rule, see [Code style rules](CONTRIBUTING.md#code-style-rules): prefer an analyzer that's built into .NET.
- **Game code:** no `finally`, `using`, `lock` or `IDisposable`, so it compiles with Zero C#. What has to be freed has a `Destroy()` method. See [docs/03-working-on-dna/01-compiler-rules.md](docs/03-working-on-dna/01-compiler-rules.md).
- **Native code:** the only native code DNA calls is the operating system's and its graphics API's, by P/Invoke. Write anything else in C#.
- **Pull requests and issues:** `gh` doesn't fill in GitHub's templates, so read them and follow them. A pull request's description has the headings and checklist of [.github/pull_request_template.md](.github/pull_request_template.md). Tick only what you checked, and leave the last box, that the person understands every change, for them. A bug report has the fields of [.github/ISSUE_TEMPLATE/bug.yml](.github/ISSUE_TEMPLATE/bug.yml) as headings, and the `bug` label. Issues are only for bugs: ideas and questions go to Discussions, as [.github/ISSUE_TEMPLATE/config.yml](.github/ISSUE_TEMPLATE/config.yml) links, unless the maintainer asks for an issue.
- **Git:** no `Co-Authored-By` lines, "Generated with" footers or any other AI attribution in commits or pull requests. The author is the person, with their GitHub handle and noreply email. Commits are signed with the person's key: never turn signing off, such as with `--no-gpg-sign`. See [docs/03-working-on-dna/02-how-we-use-ai.md](docs/03-working-on-dna/02-how-we-use-ai.md).
