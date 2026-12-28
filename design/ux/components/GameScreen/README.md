GameScreen is one full screen of a player-facing menu: the title screen, the pause screen, settings. It sets the scale, keeps everything inside the safe area, and puts the game or title art behind.

You provide a `title` and the screen's content, usually one `GameMenu`. Optional: `display` for the title screen's large title, `kicker`, a `backdrop`, `dim`, and an `overlay` for a `GameDialog`.

- It is always 16:9 and fills its width. Everything inside is sized at a 1080p reference and scaled by the screen's width, so a 24px size is 16px at 720p and 48px at 4K.
- Content stays 96px from the sides and 54px from the top and bottom at 1080p.
- One title per screen. `display` is for the title screen and results only.
- Over a paused game, pass the game as `backdrop` and set `dim`. The game is frozen and stays visible under `scrim`. Do not blur it, fade it out or desaturate it.
- Use `dim="light"` when the game cannot pause, as in an online match, and while a setting that changes the picture has focus, so the player can see its effect.
- The dim fades in over 200ms. With reduced motion it is a cut.
- A screen shows one menu. A second column of content is for reading only: it never takes focus.
- This is a player-tier component. Do not use it in the editor, and do not use editor components inside it.
