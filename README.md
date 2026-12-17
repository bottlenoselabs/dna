# DNA

A C# game framework, engine and tools, inspired by [FNA](https://github.com/FNA-XNA/FNA), [Veldrid](https://github.com/veldrid/veldrid) and [BRUTAL](https://github.com/ahwootech/BRUTAL), and reinvented for making games in modern C#. Games publish as native programs, with [NativeAOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot) or [Zero C#](https://onurgumus.github.io/zero-csharp/).

## Principles

- **The game manages its memory.** Budgets made in advance. No generating garbage and collecting it while a game plays.
- **No graphics API.** The ideas of [No Graphics API](https://github.com/sebbbi/NoGraphicsAPI), in C#: GPU memory and pointers, instead of a legacy graphics API and its pipeline states.
- **Assets cooked for the game.** An asset pipeline system that you can extend: it cooks raw assets into formats that suit the game at run time, and reloads them while the game runs.

## Documentation

- [Getting started](docs/getting-started.md)
- [Game](docs/game.md)
- [Input](docs/input.md)
- [Time](docs/time.md)
- [Collections](docs/collections.md)
- [Graphics & Compute](docs/gpu.md)
- [Assets](docs/assets.md)
- [Logging](docs/logging.md)
- [Files and paths](docs/files.md)
- [Rules](docs/rules.md)
- [Roadmap](docs/roadmap.md)
- [How we use AI](docs/ai.md)
- [Contributing](CONTRIBUTING.md)

MIT licensed. See [LICENSE](LICENSE).
