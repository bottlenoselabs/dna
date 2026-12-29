# arenaOS

arenaOS is the game in `src/cs/games/ArenaOS`: a 2D arena shooter. It's the game that [DNA Engine 2D](../02-making-a-game/16-engine-2d.md) is made for: each part of the engine lands with the part of arenaOS that uses it.

## What it has today

[Matches](#matches), a main menu, a pause menu and settings, which are [game menus](../02-making-a-game/10-ui.md#game-menus). The settings change the size of the health bar and, from the main menu, the map. A recording, a replay and a run without a window start without the main menu.

Up to four players' characters and six enemies, in one of two maps with walls, platforms and hills, and bullets that hit them:

| The player | What happens |
|---|---|
| A and D | The character runs left and right |
| W or Space | It jumps, when it's on the ground |
| The mouse | It aims at where the mouse points, and faces that way |
| The left mouse button, held | It shoots 10 bullets a second toward where it aims |
| 1 and 2 | The map changes, to Hills or Towers. The game starts in it next time |
| F1 | The [in-game editor](../02-making-a-game/13-in-game-editor.md) shows or hides |
| The key under Escape | While the editor is shown, switches between [playing and editing](../02-making-a-game/13-in-game-editor.md#playing-and-editing) |
| Escape | The game pauses, unless it's a multiplayer match, or goes back from editing to playing |

- **Its walls, platforms and hills are a [tile map](../02-making-a-game/16-engine-2d.md#tile-maps),** in front of pillars and a backdrop that are two more. The walls, platforms and hills, and where the player and the enemies start, are in a [map](../02-making-a-game/16-engine-2d.md#maps), such as `hills.map2d.json`, which can be [edited](../02-making-a-game/16-engine-2d.md#editing-a-map).
- **Each map is in a [bundle](../02-making-a-game/09-assets.md#bundles)** in `assets/raw/maps`, with its tiles' image. Only the one that's played is loaded.
- **Its camera follows the entity in the singleton `CameraTarget`,** which is this computer's player. When what it follows is out or gone, it follows the next player who's left, until this computer's player is back. It stops at the map's edges. The backdrop and the pillars in front of it [scroll more slowly](../02-making-a-game/16-engine-2d.md#layers-that-scroll-at-their-own-speed) than the map.
- **Each hill in Hills has a steep slope and a gentle one,** which a character runs up and down without sliding. On a slope, a character turns to lie flush with it, a little each step, and stands upright again on flat ground and in the air. Its collision box turns with it, so bullets hit what's drawn.
- **The enemies run back and forth and jump by a fixed rule,** with no input, so a replay plays the same.
- **An enemy shoots at the nearest player that it sees:** one that's near enough, without a wall between them. It waits a moment first, then shoots in bursts at where the player is, so running helps. Enemies' bullets pass through other enemies.
- **Four of the enemies chase the player,** by running, jumping and dropping between platforms. One that loses sight of the player goes to where it last saw them, waits a moment, and goes back to where it started. The two highest enemies guard their platforms.
- **Each enemy has its own values,** in its `Enemy`, `Character` and `Gun` components, and in `Chase` if it chases, such as how far it sees and how many shots are in a burst. The in-game editor's Entities window changes them while the game runs.
- **A bullet ends at the first character on its way,** other than the one that shot it. It takes one of the character's five health, and pushes it a little. A character without health is gone until the next match.
- **The player's health is a bar** at the bottom left, and how many enemies are left is at the top left.
- **The characters are [animated](../02-making-a-game/16-engine-2d.md#animation).** Each has a body, a head, two legs that bend at the knee, an arm, and an arm with a gun that turns to where it aims. Its clips are idle, run, jump and fall, in `assets/raw/characters`.
- **Shots flash and hits spark,** each with a [sprite animation](../02-making-a-game/16-engine-2d.md#sprite-animation). A shot also leaves smoke, and a hit throws debris, which are [particles](../02-making-a-game/16-engine-2d.md#particles).
- **The main menu and the match each have [music](../02-making-a-game/17-sounds.md#playing-music),** in `assets/raw/music`.
- **Bullets, flashes and sparks [glow](../02-making-a-game/16-engine-2d.md#glow).**
- **Each character has a [`CollisionBox`](../02-making-a-game/16-engine-2d.md#collision), and each bullet a `CollisionPoint`.** The engine lists what the bullets hit in a step, and `BulletHits` ends them in the same step.
- **Its world is made by `MapWorld`,** with these systems:
  - `NpcBehavior` gives the enemies their controls.
  - `Chasing` finds the way to the player for the enemies that chase, and gives them their controls.
  - `MoveCharacters` moves the characters along the ground, stops them at the blocks and slopes, and turns them to lie flush with the ground.
  - `Bullets` moves the bullets.
  - `Shooting` aims the characters and makes their bullets.
  - `Joining` adds and removes players, to match who's playing in the singleton `Players`.
  - `NpcSpawn` brings back the characters that are gone, while no match is counted.
  - `Matches` counts the players and enemies that are left, and ends the match. It runs after `BulletHits`.
  - `AnimateCharacters` chooses each character's clip, and turns its gun arm to where it aims.
  - `Effects` ends the flashes and sparks that have played.
  - `BulletHits` ends the bullets that hit a block or a character, makes a spark and debris there, and hurts the character. It runs in the phase `PostUpdate`, after the engine has tested the bullets' paths.
- **`spawn 5` in the in-game editor's [Console](../02-making-a-game/13-in-game-editor.md#windows)** adds five enemies that chase the players, up to 64 characters.
- **`players 4` in the Console** makes it four players, who start side by side, and `leave 2` takes the second one out. Only the player at this computer can be controlled, and the others stand still.
- **Others can [play too](../02-making-a-game/19-multiplayer.md#hosting-and-joining),** from the main menu, or with `--host` and `--join`. Only the host can start the next match or change the map, and each map has to be the same on every computer.
- **`save` and `restore` in the Console** [go back](../02-making-a-game/12-entities.md#going-back) to a moment in the match, until the map changes. `load` goes back to the last `save` after the game was closed, in the same map.
- **It also plays in a browser,** without the editor.
- **It moves in steps of a sixtieth of a second,** with a [`GameClock`](../02-making-a-game/03-time.md).
- **Its images are PNG files,** in `assets/raw`. The game shows a change while it runs, if Assetyard [is watching](../02-making-a-game/09-assets.md#watching-while-a-game-runs).

## Matches

The players win together when every enemy is gone, and lose when all of them are out of health. Their bullets hurt each other too. A second later, a screen shows who won, the match's time, and Play again and Quit to main menu.

A player who's out and leaves is still out when they come back, until the next match.

No match is counted while the player [edits](../02-making-a-game/13-in-game-editor.md#playing-and-editing) or Crowd is on. Characters then come back two seconds after they're gone, and a new match starts afterwards, with everyone at full health.

## Performance budgets

arenaOS is made to hold 60 frames a second with 64 characters and 10,000 bullets at once. Each budget is a [share of the frame](../02-making-a-game/15-profiler.md#budgets), which arenaOS declares as 16.7 milliseconds:

| Block | Budget | What it is |
|---|---|---|
| `Bullets` | 0.6% | 10,000 bullets move a step |
| `BulletHits` | 1.2% | The bullets that hit a block or a character end, each with a spark |
| `NpcBehavior` | 0.6% | 63 enemies look for the player, and get their controls |
| `Chasing` | 0.6% | 61 enemies find their way to the player |
| `Shooting` | 0.6% | 64 characters aim, and shoot |
| `MoveCharacters` | 1.2% | 64 characters move a step, stop at the blocks and slopes, and turn to the ground |
| `AnimateCharacters` | 0.6% | 64 characters choose a clip and aim their gun arms |
| `Effects` | 0.6% | The sparks that have played end |
| `AnimationPosing` | 1.8% | The engine poses the 64 characters' parts |
| `SpriteAnimating` | 0.6% | The engine steps the sparks through their frames |
| `ParticleMoving` | 3% | The engine moves the smoke and the debris |
| `CollisionDetectionBroadphase` | 0.6% | The engine gathers the 64 characters' boxes |
| `CollisionDetectionNarrowphase` | 3% | The engine tests the 10,000 bullets' paths against the blocks, the slopes and the characters' boxes |
| `CollisionHitsGathering` | 0.6% | The engine lists the bullets' hits |
| `WorldTransformUpdating` | 3% | The engine places the characters and the 10,000 bullets in the world, before the bullets are tested and again before they're drawn |
| `WorldTransformKeeping` | 0.6% | The engine keeps where they were in the last step, to draw them between steps |
| `Sprites` | 6% | The engine writes their sprites into the GPU's memory |
| `Draw order` | 1.8% | The engine sorts them into the order they're drawn in |
| `Tile maps` | 1.2% | The engine finds and draws the tiles that the camera sees, of the walls, the pillars and the backdrop |

- **The last eleven are [DNA Engine 2D's own budgets](../02-making-a-game/16-engine-2d.md#performance-budgets),** which a game that's made with it has to meet too.
- **The player can't shoot 10,000 bullets, and six enemies aren't 63,** so the in-game editor's Cheats window has a cheat for each:
  - Bullet storm fills the map with 10,000 bullets. They end at a character, don't hurt it, and make no debris.
  - Crowd fills the map with 64 characters, and no [match](#matches) is counted.

Each budget is in the code, where its block or system is defined.

## Measuring it

On a Mac, time it as [TEST-7 to TEST-9](02-handbook.md#testing) say. Build arenaOS with Zero C#, and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/games/ArenaOS -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Games.ArenaOS/release/Games.ArenaOS
```

Then:

1. Choose Play, press 1 for Hills, and open the editor with F1.
2. In Cheats, tick Bullet storm and Crowd.
3. In Performance, press Record.
4. Leave it for a minute, which is 3,600 frames at 60 frames a second.

Each block's share is then beside its budget. To check the budgets, replay a recording with [hard budgets](../02-making-a-game/15-profiler.md#hard-budgets), with `--no-window --replay-input recording.txt --hard-budgets`.

## What it measured

With Zero C#, on a Mac with an Apple M4, without a window, started with `taskpolicy -a`, as [TEST-7](02-handbook.md#testing) says. The systems' shares of the frame over the run, in the frames they ran in, in replays of four recordings: playing, shooting, the storm, and the storm with the crowd:

| Block | Budget | Share |
|---|---|---|
| `Bullets` | 0.6% | 0% to 0.02% |
| `BulletHits` | 1.2% | 0% to 0.11% |
| `MoveCharacters` | 1.2% | 0.01% to 0.05% |

Every replay was within its budgets, at thermal level 0, with a load average of 6.5.

`CollisionDetectionNarrowphase` and `CollisionHitsGathering` are measured on [DNA Engine 2D's page](../02-making-a-game/16-engine-2d.md).

The engine's parts, in four runs of 3,700 frames with the storm and the crowd on, at thermal level 0. The times are in milliseconds, from the fastest run to the slowest:

| Block | Budget, in milliseconds | On average | The slowest of 240 frames |
|---|---|---|---|
| `CollisionDetectionBroadphase` | 0.1 | 0.003 | 0.004 to 0.014 |
| `WorldTransformUpdating`, each of its two runs | 0.5 | 0.009 | 0.01 to 0.02 |
| `Sprites` | 1 | 0.04 | 0.05 to 0.06 |
| `Draw order` | 0.3 | 0.08 to 0.09 | 0.10 to 0.12 |
| `Tile maps` | 0.2 | 0.001 | 0.001 to 0.007 |

A frame took 0.96 to 1.69 milliseconds on average.

Other programs were open in every run, with a load average of 1.9 to 2.6. It isn't measured on a quiet Mac.
