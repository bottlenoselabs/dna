# Instructions for AI tools

Read [CONTRIBUTING.md](CONTRIBUTING.md) first, and follow [the handbook](docs/03-working-on-dna/03-handbook.md): how we make DNA, with a number for each guideline, such as `DESIGN-4`, to cite in reviews and pull requests.

- **Build** with `CI=true dotnet build` in `src/cs`, or rule failures are only warnings. Fix the code: never suppress a rule. `dotnet test` doesn't need `CI=true`.
- **Test** only what you change while you work, and everything in Debug and Release before a push. See [Testing](CONTRIBUTING.md#testing).
- **No comments,** not even XML documentation.
- **Game code** has no `finally`, `using`, `lock` or `IDisposable`, so Zero C# compiles it: what's freed has a `Destroy()` method. See [Compiler Rules](docs/03-working-on-dna/01-compiler-rules.md).
- **Native code** is only the operating system's and the graphics API's, by P/Invoke. Write the rest in C#.
- **Pull requests and issues:** `gh` skips GitHub's templates, so follow [the pull request template](.github/pull_request_template.md), tick only what you checked, and leave its last box for the person. Issues are for bugs, as [bug.yml](.github/ISSUE_TEMPLATE/bug.yml) asks, with the `bug` label. Ideas go to Discussions.
- **Git:** no AI attribution, such as `Co-Authored-By` lines or "Generated with" footers. The person is the author, with their GitHub handle and noreply email. Commits are signed: never turn it off. See [How we use AI](docs/03-working-on-dna/02-how-we-use-ai.md).
