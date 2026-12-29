# DNA Engine 2D

DNA Engine's 2D part is components that a game gives its [entities](12-entities.md), the systems and the renderer that place and draw them, and the boxes that they collide with. It's built on DNA Framework, in `src/cs/production/engine/Dna.Engine2D`.

The [roadmap](../01-start-here/02-roadmap.md#next) says what comes next. [arenaOS](../03-working-on-dna/06-arenaos.md) is the game it's made for.

## Adding it to a game

A game that uses it references its project, as arenaOS does:

```xml
<ItemGroup>
  <Using Include="bottlenoselabs.Dna.Engine2D" />
  <ProjectReference Include="../../production/engine/Dna.Engine2D/Dna.Engine2D.csproj" />
</ItemGroup>
```

Its shaders are cooked with [DNA's own](09-assets.md#raw-and-cooked), into every game's assets.

Its tools for the [in-game editor](13-in-game-editor.md) are in `Dna.Engine2D.Editor`. Only [a game's own plugin](14-plugins.md#a-games-own-plugin) references that, so they aren't in a published game.

## The world

- **x goes right and y goes up.**
- **Angles are in radians,** counterclockwise.
- **A unit is as long as the game says.** The [camera](#the-camera) says how many of them the image shows.

## Transforms

A `Transform` says where an entity is: a `Matrix3x2` with its position, angle and scale, and a `Depth`. It's relative to the entity's parent, the target of its [`ChildOf`](12-entities.md#relationships), or to the world when it has none:

```csharp
Transforms.AddSystems(world);

var ship = world.CreateEntity().Set(Transform.Create(new Vector2(100, 50)));
var turretOnShip = Transform.Create(new Vector2(0, 8), angle, 1) with { Depth = 1 };
var turret = world.CreateEntity().Set(turretOnShip).Add<ChildOf>(ship);

world.Progress();

var turretInWorld = turret.Get<WorldTransform>().Matrix.Translation;
```

- **`Transform.Create`** makes one from a position, or from a position, an angle and a scale. `Transform.Identity` is where the parent is. For anything else, such as a sprite that's mirrored, set `Matrix`.
- **`Transforms.AddSystems`** adds the systems that work out where each entity is in the world. They place things in the phase `PreStore`, after the game's own systems have moved them.
- **`WorldTransform`** is where the entity is in the world. The systems give one to each entity with a `Transform`, and write it again each time they run, so change the `Transform`, not this.
- **`WorldTransform.GetDrawnMatrix`** is where the entity is [drawn between steps](#between-steps).
- **A parent moves its children,** the next time the systems run.
- **A parent without a `Transform`** doesn't move or hide its children: they're placed as if they had no parent. Give it `Transform.Identity` to move or hide them with it. A parent with a `WorldTransform` and no `Transform` is one that the game places itself, and its children follow it.
- **`Hidden`** is a [tag](12-entities.md#tags) that hides an entity and everything under it, the next time the systems run. `WorldTransform.IsHidden` says whether an entity is hidden, by itself or by a parent.

## Depth and layers

`Depth` says what's on top: a sprite or a tile map with a higher depth covers one with a lower depth.

- **A child's depth is added to its parent's.** A turret with a depth of 1 is one above its ship.
- **A layer is an entity** with a `Transform`, whose children are what's on it. Give layers depths that are far apart, such as 0 for the background and 1,000 for the characters. Moving, hiding or destroying the layer does the same to everything on it.
- **Depths go from -8,388,608 to 8,388,607.** A depth past either end is drawn as that end.
- **Of two sprites with the same depth,** the one whose entity has the higher [`Slot`](12-entities.md#making-and-changing-entities) is on top. Give them different depths where it matters.
- **A tile map has one depth,** for all its tiles. A sprite with the same depth as a tile map is on top of it. Give tile maps that cover each other different depths.

### Layers that scroll at their own speed

A layer with a `Parallax` moves with the camera by its `CameraShare`, so a background that's far away scrolls more slowly than the world:

```csharp
var mountains = world.CreateEntity().Set(Transform.Identity with { Depth = -1000 }).Set(new Parallax { CameraShare = 0.8f });
```

- **0 scrolls with the world,** as a layer without a `Parallax` does. 0.5 scrolls at half its speed, and 1 stays still in the image. One below 0 scrolls faster than the world, for what's in front of it.
- **Everything on the layer moves with it,** so only the layer needs one. A child's own is added to its parent's.
- **Where the camera is at the world's origin,** everything is drawn where its transform puts it.
- **Only drawing uses it.** An entity's `WorldTransform` and its [collision](#collision) stay where they are, so use it for what's only seen.

## Sprites

A `Sprite` is an image, or a part of one, drawn as a rectangle around where its entity is:

```csharp
var image = Sprites.AddImage(world, sheet);
var whole = Sprite.Create(image);
var frame = Sprite.Create(image, new Vector2(64, 0), new Vector2(32, 32));
var glow = Sprite.Create(image) with
{
    Size = new Vector2(400, 400),
    Blend = GpuBlend.Alpha
};

var player = world.CreateEntity().Set(Transform.Create(position)).Set(frame);
```

- **`Sprites.AddImage`** adds a [texture](08-gpu.md#textures), here `sheet`, such as one from `GpuTexture.ReadFromFile`, to the world's images, for sprites of that world. Add them once, in the same order each time, because a sprite only has its image's number, which [replays check](02-input.md#checking-that-a-replay-plays-the-same). A world has at most 1,024.
- **`Sprite.Create`** takes an image. For a part of it, it takes the part's top left corner and its size, in the image's pixels.
- **`Size`** is how wide and high the sprite is, in the world's units, before its transform's scale. `Create` makes it the size of the image, or of the part.
- **Its middle is where its entity is.** For a sprite that turns around another point, such as a door around its hinge, make it the child of an entity at that point.
- **`Blend`** is `GpuBlend.None` for a cut-out sprite: a pixel whose alpha is under a half isn't drawn, and the others are drawn whole. With `GpuBlend.Alpha`, each pixel is mixed with what's behind it by its alpha, for glass, smoke and soft edges. Blended sprites cost more.
- **Sprites with different images are drawn together,** so there's no need to put images on one sheet to draw fast.
- **A sprite without an image,** such as a `default` one, isn't drawn. Don't destroy a texture while a sprite that's drawn still has its image.
- **A sprite is drawn once its entity has a `WorldTransform`,** which is after the first `world.Progress()` since it was made.

## Tile maps

A `TileMap` is a grid of cells, each with the number of a tile: a part of an image that has all the tiles, the tile set. It's for what's large and seldom changes, such as the ground, walls and backgrounds:

```csharp
var options = new TileMapOptions
{
    ColumnCount = 256,
    RowCount = 256,
    TileSet = tiles,
    TileSetColumnCount = 8,
    TileSetRowCount = 4
};
var tileMap = TileMap.Create(options).Value;
tileMap.SetTile(column, row, 9);

var ground = world.CreateEntity().Set(Transform.Create(bottomLeft)).Set(tileMap);

GpuDevice.WaitIdle();
tileMap.Destroy();
```

- **`TileMap.Create`** takes how many columns and rows of cells the map has, from 1 to 32,768 of each, and its tile set. It returns an error for a count or a size that's out of range, and for a tile set that isn't alive.
- **The tile set** is a [texture](08-gpu.md#textures) that the game made, here `tiles`, with how many columns and rows of tiles are in it. The tiles touch, with no space around them.
- **Tiles are numbered from 1,** from the tile set's top left, to the right and then down: with 8 columns, tile 9 is the first of the second row. `TileCount` is the last one. A tile set has 65,535 tiles at most.
- **0 is no tile.** A cell with 0 is empty and shows what's behind the map. A new map's cells are all empty.
- **`SetTile`** gives a cell its tile. Column 0 is the map's left and row 0 is its bottom. A cell that's outside the map, or a tile that the tile set doesn't have, is a [failed check](07-logging.md#checks).
- **`TileSize`** is how wide and high a tile is, in the world's units, before its transform's scale. Left out, a tile is as large as its pixels in the tile set.
- **Its bottom left corner is where its entity is.** Its transform moves, turns and scales it, and `Hidden` hides it. The map is drawn once its entity has a `WorldTransform`.
- **The entity's `TileMap` and the one that `Create` gave are the same map.** `SetTile` on either changes both.
- **The game destroys it,** when the GPU is done with it, as it does a texture. Don't destroy the tile set's texture while a tile map that's drawn still has it.
- **Tiles are cut out,** as a sprite with `GpuBlend.None` is.
- **A frame costs the same for a map of any size:** only the cells that the camera sees are drawn. See [what it measured](#what-it-measured).

## Maps

A `Map` is a level that's made in a file: its tiles, and the entities in it. The file is text, in the game's [raw assets](09-assets.md#raw-and-cooked), such as `maps/cave.map2d.json`:

```json
{
  "tileSet": "cave.tiles.json",
  "tiles": { "#": "Wall", "/": "SteepRisingRight" },
  "rows": [
    "#        #",
    "#   /##  #",
    "##########"
  ],
  "entities": [
    { "kind": "Player", "x": 2.5, "y": 1 }
  ]
}
```

The tile set file beside it, here `cave.tiles.json`, lists the tiles in the order of their image:

```json
{
  "tiles": [
    { "name": "Wall", "shape": "Solid" },
    { "name": "Grass" },
    { "name": "SteepRisingRight", "shape": "SteepRisingRight" }
  ]
}
```

The game reads the map, and makes what it needs from it:

```csharp
var map = Map.ReadFromFile("maps/cave.map2d"u8).Value;
tileMap.SetTile(column, row, map.GetTile(column, row));

var shapes = MapShapes.Create(map, bottomLeft, tileSize);
var level = CollisionLevel.Create(shapes.Boxes, shapes.Slopes, 32).Value;
shapes.Destroy();

foreach (ref readonly var entity in map.Entities)
{
    var kind = map.GetKindName(entity.Kind);
}

map.Destroy();
```

- **`rows`** go from the top down, and `tiles` says which tile each character is. A space is no tile. In code, row 0 is the bottom one, as in a [tile map](#tile-maps).
- **An entity's place** is in tiles, from the map's bottom left corner. What a kind is, such as `Player`, is up to the game.
- **A tile's `shape`** is what's solid of it: `Solid`, a part of a slope, or `None` when it's left out.
- **A steep slope** rises a tile for each tile across: `SteepRisingRight` or `SteepRisingLeft`.
- **A gentle slope** rises a tile for each two across, and has two tiles side by side: `GentleRisingRightLow` then `GentleRisingRightHigh`, or `GentleRisingLeftHigh` then `GentleRisingLeftLow`.
- **`MapShapes`** has the boxes and slopes of a map's tiles, for a [`CollisionLevel`](#collision). Solid tiles side by side are one box, so nothing catches between them.

### Editing a map

A map can be changed in the [in-game editor](13-in-game-editor.md), while the game runs or is paused. The game adds the map to its world, and each frame asks whether it changed:

```csharp
Maps.Add(world, map);

if (Maps.Reload(world) | Maps.TakeIsEdited(world))
{
    // Set the tile map's tiles again, make a new CollisionLevel, and make or move what world.Get<Map>().Entities has.
    Animation.Pose(world);
}
```

The [game's plugin](14-plugins.md#a-games-own-plugin) keeps a `MapEditing` in its state, and edits the map:

```csharp
State.Map = MapEditor.Create(bottomLeft, tileSize);
var player = new MapKindOptions
{
    Box = Aabb.Create(new Vector2(0, 24), new Vector2(14, 24)),
    IsOnlyOne = true
};
MapEditor.AddKind(ref State.Map, "Player"u8, player);

MapEditor.HandleEvent(ref State.Map, inputEvent, isUsed);

MapEditor.Edit(world, ref State.Map, camera, gameArea, keptClear);
MapEditor.ShowWindow(host, world, ref State.Map);
MapEditor.AddOverlay(world, State.Map);

MapEditor.Destroy(ref State.Map);
```

- **Dragging paints** the tile that's chosen in the Map window, and right-dragging erases, while [editing](13-in-game-editor.md#playing-and-editing) and the window is open.
- **A slope is dragged from one end to the other,** and is painted when the button is let go, with solid tiles under it. It's red where it can't be.
- **Clicking places an entity** of the kind that's chosen in the Map window. Dragging one moves it, and right-clicking deletes it. It's red where it can't be: in a tile with a shape, or outside the map.
- **`MapEditor.AddKind`** adds a kind to the window. `Box` is how much room it takes, around its place, and is what's shown and clicked. There's always one of a kind with `IsOnlyOne`: placing it moves it, and it can't be deleted.
- **`Maps.TakeIsEdited`** is `true` once after the map changed. `Animation.Pose` then shows what was made or moved, even while the game is paused.
- **`keptClear`** is boxes where nothing solid is painted, such as the characters'.
- **Undo and Redo** take back a whole drag, or one entity. Their keys are Cmd+Z and Cmd+Shift+Z, or with Ctrl.
- **`Save map`** writes the rows and entities to the map's raw file, and leaves the rest of the file as it is. If the file changed since the game read it, `Save over it` replaces them anyway. A published game has no raw files to save to.
- **`Map.HasUnsavedEdits`** says whether `Maps.Destroy` would lose edits, such as when a game changes its level or [quits](01-game.md#quitting). `AnimationEditor.HasUnsavedEdits` says it for clips.
- **`Maps.Reload`** reads a map that was [cooked again](09-assets.md#watching-while-a-game-runs). If it has edits that aren't saved, it waits until they're saved or undone. Another size or other tiles need the game to start again.
- **A tile is in the window** if the map's `tiles` has a character for it.

## Animation

A character that's animated is cut out: its parts, such as its body, head, legs and arms, are entities with sprites, each a child of the character, that a clip turns and moves. A clip has keys: on a track, at a time, an angle and an offset:

```csharp
var clips = AnimationClips.Create(4);
var run = clips.AddFromFile("characters/run.clip2d"u8).Value;
Animation.AddSystems(world, clips, clock.StepSeconds);

var character = world.CreateEntity().Set(Transform.Create(position)).Set(AnimationPlaying.Create(run));
var legOfCharacter = new AnimationPart
{
    Track = LegTrack,
    Joint = new Vector2(2, -7),
    Pivot = new Vector2(0, 7)
};
var leg = world.CreateEntity().Set(Transform.Identity).Set(legSprite).Set(legOfCharacter).Add<ChildOf>(character);

character.Get<AnimationPlaying>().Speed = 2;
```

- **`AnimationClips.Create`** takes how many clips there can be. Adding another returns an error.
- **`AnimationClips.AddFromFile`** adds a clip that Assetyard [cooked](09-assets.md#raw-and-cooked). A part's `Track` is its place in the clip's parts file, from 0, which `TryFindTrack` finds by its name. It returns an error for a file that isn't there or that Assetyard didn't cook, and for a clip that `Add` doesn't take.
- **`AnimationClips.Add`** makes a clip in code, from `AnimationClipOptions` and its `AnimationKey`s, in order of their track, then of their time. It returns an error for a duration that isn't above zero, a key outside the clip's time, a track that isn't from 0 to 63, or keys out of order.
- **`AnimationClips.AddKey`, `SetKey` and `RemoveKey`** change a clip's keys while the game runs, and `GetKeys` reads a track's, until the clip's keys change. `SetKey` returns an error for a time that isn't between the keys before and after it.
- **`AnimationClips.SaveToRawFile`** writes a clip's keys to its [raw file](09-assets.md#raw-and-cooked), and leaves the rest of the file as it is. Assetyard then cooks it again. It returns an error if the file changed since the game read it, and in a published game, which has no raw files.
- **`Animation.ReloadClips`,** called each frame, reads the clips that were [cooked again](09-assets.md#watching-while-a-game-runs) while the game runs, even while it's paused. A clip with edits that aren't saved keeps them. A change to a parts file needs the game to start again.
- **Between keys, a part moves in a straight line.** Before a track's first key and after its last, it stays at that key, unless the clip loops: then it moves from the last key back to the first.
- **`AnimationPlaying`** is the clip that a character plays, how far into it it is, in `Seconds`, and its `Speed`. `Create` starts a clip from its beginning at a speed of 1. A speed below zero plays it backward.
- **A new clip can blend in.** `AnimationPlaying.Create(run, 0.1f)` moves each part from its pose to the new clip's over a tenth of a second, also when another blend hasn't ended. `BlendSeconds` is what's left of it. `AddedAngle` isn't blended.
- **A clip that doesn't loop stops at its end,** and one that loops starts again.
- **`AnimationPart`** makes an entity a part of the clip that its parent plays. A part of a part, such as a shin on a leg, is its child, and follows the same clip. `Joint` is where it's held, from the middle of its parent, and `Pivot` is where it turns, from its own middle. A track's angle turns it around its pivot, and its offset moves its joint.
- **`AddedAngle`** turns a part on top of its clip, such as an arm that aims.
- **A part with no keys in its clip,** or whose character plays no clip, rests: its pivot is on its joint, unturned.
- **`Animation.AddSystems`** adds `AnimationPosing`, which runs in the phase `PostUpdate`, after the game's systems have chosen what to play. It writes each part's `Transform.Matrix` and keeps its `Depth`.
- **`AnimationClips` is the world's singleton,** which `AddSystems` sets. The game destroys it.
- **`AnimationEditor.ShowWindow(host, world, ref editing)`,** in `Dna.Engine2D.Editor`, adds a window to the [in-game editor](13-in-game-editor.md) that lists the clips, and shows the one that's chosen in a [timeline](10-ui.md#timelines). Scrubbing it poses each character that plays the clip, with `Animation.PoseAt`, even while the game is paused. The key that's selected can be edited or removed, and `Add key` adds one at the playhead. `Save clip` saves it to its raw file.

### Sprite animation

A `SpriteAnimation` steps an entity's `Sprite` through the frames of an image, for things such as muzzle flashes and hits:

```csharp
var firstFrame = Sprite.Create(sparks, Vector2.Zero, new Vector2(16, 16));
var spark = world.CreateEntity()
    .Set(Transform.Create(position))
    .Set(firstFrame)
    .Set(SpriteAnimation.Create(firstFrame, 4, 30));

if (spark.Get<SpriteAnimation>().HasEnded)
{
    spark.Destroy();
}
```

- **`SpriteAnimation.Create`** takes the first frame, how many frames there are, and how many are shown in a second. The frames are side by side in the image, from left to right. Ones that don't fit in it are a [failed check](07-logging.md#checks).
- **It plays once,** and stays at its last frame. With `IsLooping`, it starts again.
- **`HasEnded`** says when its last frame has had its time. The game then destroys the entity, or sets `Seconds` to 0 to play it again.
- **`Animation.AddSystems`** adds `SpriteAnimating`, which steps them in the phase `PostUpdate`.

## Particles

A `ParticleBurst` says how to throw out many small sprites that move by themselves and then end, for things such as smoke and debris:

```csharp
Particles.AddSystems(world, stepSeconds);

var burst = new ParticleBurst
{
    Sprite = Sprite.Create(chip),
    Count = 6,
    Position = position,
    Direction = Vector2.UnitY,
    SpreadRadians = MathF.PI / 2,
    SlowestUnitsPerSecond = 80,
    FastestUnitsPerSecond = 260,
    UnitsPerSecondSquared = new Vector2(0, -900),
    ShortestSeconds = 0.3f,
    LongestSeconds = 0.6f
};
Particles.Emit(world, burst);
```

- **Each particle's direction, speed and time are random,** within what the burst says. They're the same in a replay.
- **`UnitsPerSecondSquared`** is how its velocity changes, such as gravity.
- **`MostRadiansPerSecond`** is the fastest that a particle turns, either way.
- **`FrameCount`** gives it a [sprite animation](#sprite-animation) that lasts as long as it does. That needs `Animation.AddSystems`.
- **A particle is an entity,** so it counts toward the [entities' memory](12-entities.md) and the sprites that a renderer draws.

## The camera

A `Camera` says which part of the world is drawn. `Position` is the point of the world in the middle of the image, and `Size` is how many units the image shows across and up:

```csharp
var aspect = (float)renderTarget.Width / renderTarget.Height;
var camera = new Camera
{
    Position = player.Get<WorldTransform>().GetDrawnMatrix(stepFraction).Translation,
    Size = new Vector2(720 * aspect, 720)
};
```

The game keeps its camera, such as in a [singleton](12-entities.md#singletons), and passes it to `Draw`. A `Size` that isn't above zero is a [failed check](07-logging.md#checks).

`GetWorldPosition` gives the point of the world that's under a pixel of the image, such as where the mouse points:

```csharp
var imageSize = new Vector2(renderTarget.Width, renderTarget.Height);
var aimAt = camera.GetWorldPosition(inputEvent.MousePosition, imageSize);
```

It takes a position in pixels from the image's top left, as [`MousePosition`](02-input.md#mouse) is, and the image's size.

### Sounds from a place

`GetSoundVolume` gives the left and right volume of a [sound](17-sounds.md) somewhere in the world:

```csharp
world.Get<SoundQueue>().Play(shot, world.Get<Camera>().GetSoundVolume(muzzle));
```

A sound in view is at full volume, toward its side of the image. Outside, it's quieter the farther it is, and silent from one view's width away.

### Looking around while editing

An `EditorCamera` looks around the world while the [in-game editor](13-in-game-editor.md#playing-and-editing) is editing, also while the game is paused. The game's plugin keeps one in its state, and changes the world's `Camera` with it:

```csharp
isUsed |= State.Camera.HandleEvent(inputEvent, isUsed);

ref var camera = ref world.Get<Camera>();
State.Camera.Update(host.HasInput, camera, gameArea, area, Ui.State.ElapsedTime);
camera = State.Camera.GetCamera(camera);
```

- **To move,** hold W, A, S or D, or the arrow keys. Or drag with the middle mouse button, or with the left one while holding Space.
- **To zoom** at the mouse, turn the wheel, or scroll on a trackpad.
- **It starts where the game's camera is,** each time that editing starts. While playing, `GetCamera` gives the game's camera.
- **`area`** is the part of the world to look around in, such as the map. The middle of the view stays in it, and it can be zoomed out until all of it is seen.
- **What's edited needs this camera too,** such as [`MapEditor.Edit`](#editing-a-map).

## Drawing

A `Renderer` draws a world's sprites and tile maps. Make one when the game starts, for the format of what it draws to, and destroy it when the GPU is done with it:

```csharp
var renderer = Renderer.Create(GpuFormat.Bgra8Srgb).Value;

if (frame.TryGetRenderTarget(out var renderTarget))
{
    var renderPass = new GpuRenderPass
    {
        ColorTarget = renderTarget,
        ClearColor = skyColor,
        DepthTarget = renderer.GetDepthTarget(renderTarget)
    };
    commands.BeginRenderPass(renderPass);
    renderer.Draw(commands, world, camera, stepFraction);
    commands.EndRenderPass();
}

GpuDevice.WaitIdle();
renderer.Destroy();
```

- **`Draw`** goes in the game's own render pass, so the game draws what it likes before and after it, such as the [Ui](10-ui.md) on top. It draws every sprite and tile map of the world that has a `WorldTransform` and isn't hidden.
- **A renderer draws once a frame.** A second view of a world, such as a map with its own camera, has its own `Renderer`, and a render pass with that renderer's depth target.
- **The render pass needs a depth target,** which `GetDepthTarget` gives. A [pipeline](08-gpu.md#depth) without `DepthCompare`, such as the Ui's, draws over the sprites.
- **`RendererOptions.MaximumSpriteCount`** is the most sprites it draws in a frame: 16,384 unless the game says otherwise, and at most 1,000,000. When a world has more, it leaves out the rest and logs a warning once.
- **It draws 64 tile maps in a frame at most,** `Renderer.MaximumTileMapCount`, counting only those that the camera sees a part of. When there are more, it leaves out the rest and logs a warning once.
- **`RendererOptions.Filter`** is `Nearest`, for images made of pixels that stay sharp, or `Linear`, to blend them.

### Between steps

`Draw` takes how far the [clock](03-time.md#steps) is from the last step to the next, and draws each entity between where it was in the last two steps, so movement looks smooth:

```csharp
var stepFraction = clock.IsPaused ? 1 : clock.StepFraction;
```

- **Follow what's drawn with the camera,** as [above](#the-camera), and aim with that camera, so that the mouse points at what the player sees.
- **An entity that's new, or no longer hidden,** is drawn where it is now, or moves with its parent. After `Animation.Pose` or `PoseAt`, the whole world is drawn where it is now.
- **An entity that the game puts somewhere else** is drawn on the way there. To make it jump, give it `Hidden` for a step.
- **An entity that's mirrored, or turns more than a quarter turn in a step,** turns at once.
- **While the clock is paused, 1** draws the newest step.

### Glow

An entity with a `Sprite` and a `Glow` shines on what's around it, in its sprite's colors:

```csharp
var lamp = world.CreateEntity()
    .Set(Transform.Create(position))
    .Set(Sprite.Create(image))
    .Set(new Glow { Strength = 1.5f });
```

A `GlowRenderer` draws the glow. The game draws the world in its world pass, and the `GlowRenderer` draws the world and the glow to the image:

```csharp
var glowRenderer = GlowRenderer.Create(GpuFormat.Bgra8Srgb).Value;

commands.BeginRenderPass(glowRenderer.GetWorldPass(ref renderer, gameArea, skyColor));
renderer.Draw(commands, world, camera, stepFraction);
commands.EndRenderPass();
glowRenderer.Blur(commands, ref renderer);

commands.BeginRenderPass(new GpuRenderPass { ColorTarget = renderTarget });
commands.SetViewport(gameArea);
glowRenderer.Draw(commands);
commands.EndRenderPass();
```

- **`Strength`** is from 0, for none, to `GlowRenderer.MaximumStrength`, 4.
- **A glow is hidden with its sprite,** behind what's in front of it. A child doesn't get its parent's.
- **`GetWorldPass`** takes the part of the image that shows the world, such as `GpuViewport.Create(renderTarget)`.
- **`Blur`** is called outside a render pass.
- **What's drawn after `Draw`,** such as the Ui, doesn't glow.
- **It draws once a frame,** as a renderer does.

## Collision

Collision has shapes of its own, apart from what's drawn. A `CollisionLevel` has a level's boxes and slopes that don't move, such as its ground, walls, platforms and hills, and says where something that moves hits them:

```csharp
Span<Aabb> boxes = stackalloc Aabb[2];
boxes[0] = Aabb.Create(groundCenter, groundHalfSize);
boxes[1] = Aabb.Create(platformCenter, platformHalfSize);
Span<Slope> slopes = stackalloc Slope[1];
slopes[0] = new Slope { Box = Aabb.Create(hillCenter, hillHalfSize), IsRisingRight = true };
var level = CollisionLevel.Create(boxes, slopes, 32).Value;

var displacement = velocity * stepSeconds;
if (level.TryHitBox(position, halfSize, displacement, out var hit))
{
    position = hit.Position;
    velocity = Vector2.Zero;
}
else
{
    position += displacement;
}

level.Destroy();
```

- **An `Aabb`** is a box whose sides go along x and y, from `Minimum`, its bottom left corner, to `Maximum`, its top right. `Aabb.Create` makes one from its center and half its size.
- **A `Slope`** is ground that rises across its `Box`, from one bottom corner to the opposite top corner: to the right when `IsRisingRight`, and to the left when not. It's solid under that line. Its box's size sets its steepness.
- **`CollisionLevel.Create`** takes the boxes and the slopes, which it copies, and a cell size, in the world's units: about as large as the largest thing that moves among them. It returns an error for a cell size that isn't above zero, for a box whose `Maximum` isn't right of and above its `Minimum`, and for a cell size that's too small for how far apart the shapes are.
- **`TryHitBox`** takes a box that moves, as its center and half its size, and its displacement: how far it moves in the step. It says whether one of the shapes stops it on the way. Give it `across` too, the direction of the box's bottom side, for a box that's turned, such as a character that lies flush with a slope.
- **`TryHitSegment`** does the same for a point that moves, such as a bullet.
- **`CollisionHit.Position`** is where the center, or the point, is when it touches the shape that it hits first. **`Normal`** points out of the side that was hit: up for a box's top, which is ground to stand on, and up and to one side for a slope.
- **To slide along what was hit,** move to `Position`, and ask again with what's left of the displacement, without its part along the normal, as arenaOS's `MoveCharacters` does. Three times in a step is enough, with slopes.
- **Touching isn't a hit.** A box that stands on the ground hits it only when its displacement goes down. Along a slope or a turned box's side, a box that's in by no more than rounding counts as touching.
- **`OverlapsBox`** says whether a box, turned or not, is inside one of the shapes, such as before a character turns.
- **A box that starts inside one of the shapes isn't stopped by it,** so it can get out. A segment that starts inside one hits where it starts, with a `Normal` of zero.
- **An `Aabb` answers for itself too,** with `Overlaps`, `TryHitSegment` and `TryHitBox`, for the few boxes that move, such as a character's.
- **A `CollisionLevel` isn't a component.** Set it as the world's [singleton](12-entities.md#singletons), where the game's systems and the engine's find it.
- **Its shapes don't change.** For a level that changes, destroy it and make another.
- **A [tile map](#tile-maps) is only drawn.** The game adds a box or a slope for each thing that's solid, such as one box for a platform that's many tiles wide. A [map](#maps) makes them from its tiles.
- **The game destroys it.** Asking one that isn't alive is a [failed check](07-logging.md#checks).

What moves, such as a character, is an entity with a `CollisionBox`. A point that moves, such as a bullet, is an entity with a `CollisionPoint`. Each time the world's systems run, `CollisionHits` lists what the points hit:

```csharp
Transforms.AddSystems(world);
Collision.AddSystems(world);
world.Set(level);

var box = new CollisionBox { Box = Aabb.Create(Vector2.Zero, halfSize) };
var character = world.CreateEntity().Set(Transform.Create(position)).Set(box);
var bullet = world.CreateEntity().Set(Transform.Create(muzzle)).Set(default(CollisionPoint));

world.Progress();

var hits = world.Get<CollisionHits>().AsSpan();
foreach (ref readonly var hit in hits)
{
    if (hit.Point.IsAlive)
    {
        hit.Point.Destroy();
    }
}
```

- **A `CollisionBox`** has a `Box`, an `Aabb` relative to its entity: `Aabb.Create(Vector2.Zero, halfSize)` is a box around it. The entity's transform moves, scales and mirrors the box. An entity that's [`Hidden`](#transforms) has none.
- **A box turns with its entity.** An entity that's skewed, by a turned parent and a child that's scaled more one way than the other, has the box around its box.
- **A `CollisionPoint`** makes its entity a point that's tested along its path: from where it was in the world when the systems last ran, to where it is now. The first time, it's tested where it is, so a bullet that's made and moved in the same step isn't tested on the way.
- **A point that's `Hidden` isn't tested,** and its path starts again where it shows. To move a point without testing the way, set its `CollisionPoint` again.
- **`Collision.AddSystems`** adds three systems: `CollisionDetectionBroadphase` gathers the entities' boxes, `CollisionDetectionNarrowphase` tests each point's path against them, on all of the CPU's cores, and `CollisionHitsGathering` lists the hits. They run in the phase `OnValidate`, after the game's systems in `OnUpdate` have moved things. It adds the singletons `CollisionEntities`, `CollisionHits` and `CollisionOverlay` too, and the world frees them all.
- **It places the entities in the world first,** in `OnValidate` too. So in a world with collision, `WorldTransformUpdating` runs twice in a step: before the points are tested, and in `PreStore` for what's drawn.
- **The level is the world's `CollisionLevel`,** which the game sets with `world.Set`, and destroys. A world without one has no level.
- **`CollisionHits`** has the hits of the last run only. `CollisionHit.Point` is the entity whose point it is. `Entity` is the entity whose box was hit, and none for one of the level's boxes.
- **A point has two hits at most:** the first entity's box on its path, then the level's box that stops it. An entity behind where the level stops the point isn't hit.
- **The game reads the hits in the phase `PostUpdate`,** as arenaOS's `BulletHits` does, so a bullet ends in the step that it hits. What the game changes there, such as an entity that it hides, is placed in the world again in `PreStore`. An entity that was destroyed since is still named, so check `IsAlive`.
- **Give a point and a box to different entities.** A point hits its own entity's box.
- **`CollisionEntities.TryHitSegment`** asks the entities' boxes at any time, as a `CollisionLevel`'s does. Its hit has no `Point`.

### Seeing collision

`CollisionEditor` has a Collision window for the [in-game editor](13-in-game-editor.md), and an overlay that it adds to [`DebugDraw`](13-in-game-editor.md#shapes-in-the-world). The [game's plugin](14-plugins.md#a-games-own-plugin) shows both:

```csharp
CollisionEditor.ShowWindow(host, world, ref State.Collision);
CollisionEditor.AddOverlay(world, camera, State.Collision);
```

- **The window's checkboxes show** the level's boxes and slopes, each entity's box as it's turned, each point's path in the last step, and the last step's hits with their normals.
- **They're a `CollisionOverlay`,** which the plugin keeps in its state. With all of them off, `AddOverlay` adds nothing.
- **Hide the game** covers what the game draws, so only collision shows.
- **It shows the newest step,** which is a little ahead of what's [drawn between steps](#between-steps). Pause to compare them.
- **Each shape is filled lightly and outlined,** over what's drawn.

## Performance budgets

Each part has a [budget](15-profiler.md#budgets) in the code: a share of a frame of 60 frames a second, 16.7 milliseconds. They're for a world of 10,000 sprites that all move, with Zero C#, on a Mac with an Apple M4:

| Block | Budget | In milliseconds | What it is |
|---|---|---|---|
| `WorldTransformUpdating` | 3% | 0.5 | 10,000 entities with a parent are placed in the world, in a step |
| `WorldTransformKeeping` | 0.6% | 0.1 | Where 10,000 entities were in the last step is kept, in a step |
| `Sprites` | 6% | 1 | 10,000 sprites are written into the GPU's memory |
| `Draw order` | 1.8% | 0.3 | 10,000 sprites are sorted, and the order is copied into the GPU's memory |
| `Tile maps` | 1.2% | 0.2 | The cells that the camera sees are found and drawn, for every tile map, whatever its size |
| `CollisionDetectionBroadphase` | 0.6% | 0.1 | The boxes of 64 entities are gathered, in a step |
| `CollisionDetectionNarrowphase` | 3% | 0.5 | 10,000 points are tested against a level's boxes and slopes and 64 entities' boxes, in a step |
| `CollisionHitsGathering` | 0.6% | 0.1 | The hits of 10,000 points are listed, in a step |
| `AnimationPosing` | 1.8% | 0.3 | 64 characters of 8 parts are posed, in a step |
| `SpriteAnimating` | 0.6% | 0.1 | 1,000 sprites show their frame, in a step |
| `ParticleMoving` | 3% | 0.5 | 10,000 particles move, in a step |

All but `ParticleMoving` are measured with [arenaOS](../03-working-on-dna/06-arenaos.md#measuring-it), which has fewer entities with a parent than `WorldTransformUpdating`'s budget is for. A question that the game asks has no block: its time is in the game's system that asks, such as arenaOS's `MoveCharacters`.

## What it measured

With Zero C#, on a Mac with an Apple M4, without a window, started with `taskpolicy -a`, as [TEST-7](../03-working-on-dna/02-handbook.md#testing) says, in 3,600 frames of one step each. The world was a sun, 100 planets as its children, and 99 moons under each planet. The times are in milliseconds:

| Block | Target | On average | The slowest of 240 frames |
|---|---|---|---|
| `WorldTransformUpdating` | 0.5 | 0.16 | 0.17 |
| `Sprites` | 1 | 0.04 | 0.05 |
| `Draw order` | 0.3 | 0.16 | 0.19 |

A frame took 0.58 milliseconds on average. How long the GPU takes to draw the sprites isn't measured, so it has no target.

`Tile maps` was measured with arenaOS, the same way, in 3,700 frames with 10,000 bullets, beside other work, with a load average of 4 to 6. The times are in milliseconds:

| Tile maps | On average | The slowest of 240 frames |
|---|---|---|
| arenaOS's two, in six runs | 0.0006 | 0.001 to 0.007 |
| The same, with the backdrop 4,096 by 4,096 cells, then 16,384 by 16,384, in a run of each | 0.001 | 0.001 |
| 64, the most a renderer draws, each 256 by 256, in three runs | 0.02 to 0.03 | 0.03 to 0.04 |

The collision's blocks were measured with arenaOS's crowd of 64 characters and its storm of 10,000 bullets, the same way, in four runs, with a load average of 1.9 to 2.6. `CollisionDetectionBroadphase` took 0.003 milliseconds on average and 0.004 to 0.014 in the slowest of 240 frames. In four runs of 1,800 frames, with a load average of 3.1 to 5, `CollisionDetectionNarrowphase` took 0.10 milliseconds on average and `CollisionHitsGathering` 0.01.
