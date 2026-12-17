# Principles

DNA is inspired by [FNA](https://github.com/FNA-XNA/FNA), [Veldrid](https://github.com/veldrid/veldrid) and [BRUTAL](https://github.com/ahwootech/BRUTAL), and reinvented for making games in modern C#. These are the ideas it's built on:

- **The game manages its memory.** Budgets made in advance. No generating garbage and collecting it while a game plays. See [Collections](../02-making-a-game/05-collections.md).
- **No graphics API.** The ideas of [No Graphics API](https://github.com/sebbbi/NoGraphicsAPI), in C#: GPU memory and pointers, instead of a legacy graphics API and its pipeline states. See [Graphics & Compute](../02-making-a-game/08-gpu.md).
- **Assets cooked for the game.** An asset pipeline system that you can extend: it cooks raw assets into formats that suit the game at run time, and reloads them while the game runs. See [Assets](../02-making-a-game/09-assets.md).
