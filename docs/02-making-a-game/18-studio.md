# DNA Studio

DNA Studio is an app next to your game. It starts the game, and has a chat with Claude, Anthropic's AI model. Cook its assets once, then start it:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs/production/studio/Dna.Studio
dotnet run --project src/cs/production/studio/Dna.Studio
```

## Starting a game

Choose one of the games in `src/cs/games`. Both buttons cook its assets and build it first:

- **Play** opens the game in a window of its own, with its [in-game editor](13-in-game-editor.md).
- **Play Without a Window** plays 600 frames and says how the game ended, to test it.

**Stop** ends what's running, and so does closing DNA Studio. A game that hangs ends when Stop is pressed again.

The game's log and errors are in the terminal that DNA Studio was started from.

## The chat

It needs [Claude Code's `claude` command](https://code.claude.com/docs/en/setup), which its VS Code extension doesn't add, and an API key from the [Claude Console](https://platform.claude.com). Set the key in a terminal, as `ANTHROPIC_API_KEY`, and start DNA Studio from there. Each question is billed to the key.

- **Claude knows only what you type.** It can't see the game, read files or run anything.
- **What you type goes to Anthropic,** and each chat is kept in Claude Code's folder on your computer.
