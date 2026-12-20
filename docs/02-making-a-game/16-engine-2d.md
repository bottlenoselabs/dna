# DNA Engine 2D

DNA Engine's 2D part is components that a game gives its [entities](12-entities.md), and the systems and the renderer that place and draw them. It's built on DNA Framework, in `src/cs/production/engine-2d/Dna.Engine2D`, and uses only what a game can.

Today it has transforms with parents, sprites, tile maps and a camera. Collision and animation come next: see the [roadmap](../01-start-here/02-roadmap.md#now). [arenaOS](../03-working-on-dna/06-arenaos.md) is the game it's made for, and each part lands with the part of arenaOS that uses it.

## Adding it to a game

A game that uses it references its project, as `examples/Orbits` does, and is built with it, with .NET and with Zero C#:

```xml
<ItemGroup>
  <Using Include="bottlenoselabs.Dna.Engine2D" />
  <ProjectReference Include="../../production/engine-2d/Dna.Engine2D/Dna.Engine2D.csproj" />
</ItemGroup>
```

It isn't a [plugin](14-plugins.md), because a game that's made with it can't go without it. A game that doesn't reference it has none of its code. Its shaders are cooked with [DNA's own](09-assets.md#raw-and-cooked), into every game's assets, as `Dna/Engine2D/Sprites.shader` and `Dna/Engine2D/TileMaps.shader`.

## The world

- **x goes right and y goes up.**
- **Angles are in radians,** counterclockwise.
- **A unit is as long as the game says.** The [camera](#the-camera) says how many of them the screen shows. `Sprite.Create` makes a sprite as many units wide and high as its picture has pixels, and a [tile map](#tile-maps)'s tiles are as large as their pixels unless it says otherwise.

## Transforms

A `Transform2D` says where an entity is: a `Matrix3x2` with its position, angle and scale, and a `Depth`. It's relative to the entity's parent, the target of its [`ChildOf`](12-entities.md#relationships), or to the world when it has none:

```csharp
Transforms2D.AddSystems(world);

var ship = world.CreateEntity().Set(Transform2D.Create(new Vector2(100, 50)));
var turretOnShip = Transform2D.Create(new Vector2(0, 8), angle, 1) with { Depth = 1 };
var turret = world.CreateEntity().Set(turretOnShip).Add<ChildOf>(ship);

world.Progress();

var turretInWorld = turret.Get<WorldTransform2D>().Matrix.Translation;
```

- **`Transform2D.Create`** makes one from a position, or from a position, an angle and a scale. `Transform2D.Identity` is where the parent is. For anything else, such as a sprite that's mirrored, set `Matrix`.
- **`Transforms2D.AddSystems`** adds the systems that work out where each entity is in the world, in the phase `PreStore`: after the game's own systems have moved things, each time the game calls `world.Progress()`.
- **`WorldTransform2D`** is where the entity is in the world: its matrix times its parent's, and so on up. An entity with a `Transform2D` gets one the first time the systems run, and they write it again each time, so change the `Transform2D`, not this.
- **A parent moves its children.** Change a parent's `Transform2D`, and everything under it follows the next time the systems run. Destroying a parent destroys its children.
- **A parent without a `Transform2D`,** such as an entity that only groups others, doesn't move or hide its children: they're placed as if they had no parent. Give it `Transform2D.Identity` to move or hide them with it. A parent with a `WorldTransform2D` and no `Transform2D` is one that the game places itself, and its children follow it.
- **`Hidden`** is a [tag](12-entities.md#tags): `entity.Add<Hidden>()` hides an entity and everything under it, and `Remove<Hidden>()` shows them again, the next time the systems run. `WorldTransform2D.IsHidden` says whether an entity is hidden, by itself or by a parent.

## Depth and layers

`Depth` says what's on top: a sprite or a tile map with a higher depth covers one with a lower depth, whichever was made first.

- **A child's depth is added to its parent's.** A turret with a depth of 1 is one above its ship, whatever the ship's depth is.
- **A layer is an entity** with a `Transform2D`, whose children are what's on it. Give layers depths that are far apart, such as 0 for the background, 1,000 for the characters and 2,000 for the bullets. Moving, hiding or destroying the layer does the same to everything on it.
- **Depths go from -8,388,608 to 8,388,607.** A depth past either end is drawn as that end.
- **Of two sprites with the same depth,** the one whose entity has the higher [`Slot`](12-entities.md#making-and-changing-entities) is on top. That's the one made later, until a new entity takes the slot of one that was destroyed. It's the same each time the game plays, but give them different depths where it matters.
- **A tile map has one depth,** for all its tiles. A sprite with the same depth as a tile map is on top of it. Give tile maps that cover each other different depths.

## Sprites

A `Sprite` is a picture, or a part of one, drawn as a rectangle around where its entity is:

```csharp
var whole = Sprite.Create(sheet);
var frame = Sprite.Create(sheet, new Vector2(64, 0), new Vector2(32, 32));
var glow = Sprite.Create(sheet) with
{
    Size = new Vector2(400, 400),
    Blend = GpuBlend.Alpha
};

var player = world.CreateEntity().Set(Transform2D.Create(position)).Set(frame);
```

- **`Sprite.Create`** takes a [texture](08-gpu.md#textures) that the game made, here `sheet`, and for a part of it, the part's top left corner and its size, in the picture's pixels. A picture's first row is its top.
- **`Size`** is how wide and high the sprite is, in the world's units, before its transform's scale. `Create` makes it the size of the picture, or of the part.
- **Its middle is where its entity is.** For a sprite that turns around another point, such as a door around its hinge, make it the child of an entity at that point.
- **`Blend`** is `GpuBlend.None` for a cut-out sprite: a pixel of the picture whose alpha is under a half isn't drawn, and the others are drawn whole. With `GpuBlend.Alpha`, each pixel is mixed with what's behind it by its alpha, for glass, smoke and soft edges.
- **Blended sprites cost more.** Cut-out sprites are drawn from the nearest to the farthest, so the GPU skips the pixels that are covered. Blended ones are drawn after them, from the farthest to the nearest, and every pixel of each is drawn.
- **Sprites with different pictures are drawn together.** A sprite carries its picture's `GpuId`, and the shader reads the picture through it, so there's one draw for all the cut-out sprites and one for all the blended ones, and no need to put pictures on one sheet to draw fast.
- **A sprite without a picture,** such as a `default` one, isn't drawn. Don't destroy a texture while a sprite that's drawn still has it.
- **A sprite is drawn once its entity has a `WorldTransform2D`,** which is after the first `world.Progress()` since it was made.

## Tile maps

A `TileMap` is a grid of cells, each with the number of a tile: a part of a picture that has all the tiles, the tile set. It's for what's large and seldom changes, such as the ground, walls and backgrounds:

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

var ground = world.CreateEntity().Set(Transform2D.Create(bottomLeft)).Set(tileMap);

GpuDevice.WaitIdle();
tileMap.Destroy();
```

- **`TileMap.Create`** takes how many columns and rows of cells the map has, from 1 to 32,768 of each, and its tile set: a [texture](08-gpu.md#textures) that the game made, here `tiles`, and how many columns and rows of tiles are in it. The tiles touch, with no space around them. It returns an error for a count or a size that's out of range, and for a tile set that isn't alive.
- **Tiles are numbered from 1,** from the tile set's top left, to the right and then down: with 8 columns, tile 9 is the first of the second row. `TileCount` is the last one. A tile set has 65,535 tiles at most.
- **0 is no tile.** A cell with 0 is empty and shows what's behind the map. A new map's cells are all empty.
- **`SetTile`** gives a cell its tile. Column 0 is the map's left and row 0 is its bottom, because y goes up. A cell that's outside the map, or a tile that the tile set doesn't have, is a [failed check](07-logging.md#checks).
- **`TileSize`** is how wide and high a tile is, in the world's units, before its transform's scale. Left out, a tile is as large as its pixels in the tile set.
- **Its bottom left corner is where its entity is.** Its transform moves, turns and scales it, as it does a sprite, and `Hidden` hides it.
- **The entity's `TileMap` and the one that `Create` gave are the same map.** `SetTile` on either changes both, and the map is drawn once its entity has a `WorldTransform2D`.
- **The game destroys it,** when the GPU is done with it, as it does a texture. Then the entity's `TileMap` isn't alive, and it isn't drawn. Don't destroy the tile set's texture while a tile map that's drawn still has it.
- **Tiles are cut out,** as a sprite with `GpuBlend.None` is: a pixel whose alpha is under a half isn't drawn. A blended sprite in front of a tile map is mixed with its tiles.
- **A tile's neighbors in the tile set don't show at its edges,** with `Linear` either: a tile is drawn from the middle of its first pixel to the middle of its last.
- **Its cells are in the GPU's memory,** 2 bytes each, and nowhere else: a map of 256 by 256 cells takes 0.125 MB. `SetTile` writes those 2 bytes, and the next frame that's drawn has the change, as can one that the GPU is still drawing. Nothing is copied.
- **A frame costs the same for a map of any size.** Each frame, the renderer finds the cells that the camera sees, and draws them with one draw. The GPU looks up each cell's tile, and draws nothing for an empty cell. See [what it measured](#what-it-measured).
- **A tile map is only what's drawn.** Collision, which comes next, has shapes of its own and doesn't read the cells, so what a thing looks like and what it collides with can differ.

## The camera

A `Camera2D` says which part of the world is drawn: `Position` is the point of the world in the middle of the picture, and `Size` is how many units the picture shows across and up:

```csharp
var aspect = (float)renderTarget.Width / renderTarget.Height;
var camera = new Camera2D
{
    Position = player.Get<WorldTransform2D>().Matrix.Translation,
    Size = new Vector2(720 * aspect, 720)
};
```

The camera isn't a component: the game passes one to `Draw`. A `Size` that isn't above zero is a [failed check](07-logging.md#checks).

`GetWorldPosition` gives the point of the world that's under a pixel of the picture, such as where the mouse points:

```csharp
var pictureSize = new Vector2(renderTarget.Width, renderTarget.Height);
var aimAt = camera.GetWorldPosition(inputEvent.MousePosition, pictureSize);
```

It takes a position in pixels from the picture's top left, as [`MousePosition`](02-input.md#mouse) is, and the picture's size, which fails a check if it isn't above zero. A position outside the picture gives a point outside what the camera shows.

## Drawing

A `Renderer2D` draws a world's sprites and tile maps. Make one when the game starts, for the format of what it draws to, and destroy it when the GPU is done with it:

```csharp
var renderer = Renderer2D.Create(GpuFormat.Bgra8Srgb).Value;

if (frame.TryGetRenderTarget(out var renderTarget))
{
    var renderPass = new GpuRenderPass
    {
        ColorTarget = renderTarget,
        ClearColor = skyColor,
        DepthTarget = renderer.GetDepthTarget(renderTarget)
    };
    commands.BeginRenderPass(renderPass);
    renderer.Draw(commands, world, camera);
    commands.EndRenderPass();
}

GpuDevice.WaitIdle();
renderer.Destroy();
```

- **`Draw`** goes in the game's own render pass, so the game draws what it likes before and after it, such as the [Ui](10-ui.md) on top. It draws every sprite and tile map of the world that has a `WorldTransform2D` and isn't hidden: the cut-out sprites, then the tile maps, then the blended sprites.
- **A renderer draws once a frame.** It writes the sprites, and what it draws of each tile map, into one half of its memory, then the other, for the two frames that the GPU can be drawing, so a second `Draw` in the same frame would write over what the GPU may still be reading. A second view of a world, such as a map drawn to a render texture with a camera of its own, has a `Renderer2D` of its own, and a render pass of its own with that renderer's depth target.
- **The render pass needs a depth target,** which `GetDepthTarget` gives: a depth texture as large as the render target, that the renderer keeps and makes again when the size changes. A [pipeline](08-gpu.md#depth) without `DepthCompare`, such as the Ui's, draws over the sprites.
- **`Renderer2DOptions.MaximumSpriteCount`** is the most sprites it draws in a frame, 16,384 unless the game says otherwise, and at most 1,000,000. When a world has more, it leaves out the rest and logs a warning once.
- **It draws 64 tile maps in a frame at most,** `Renderer2D.MaximumTileMapCount`, counting only those that the camera sees a part of. When there are more, it leaves out the rest and logs a warning once.
- **`Renderer2DOptions.Filter`** is `Nearest`, for pictures made of pixels that stay sharp, or `Linear`, to blend them.
- **The memory is taken at the start** and stays the same: 24 bytes for each sprite, and 120 bytes of the GPU's, for the two frames that the GPU can be drawing. 16,384 sprites take 0.38 MB, and 1.91 MB of the GPU's, with the 0.03 MB that it has for the tile maps it draws. A tile map's cells are the map's own.
- **Each frame, it writes every sprite again:** where it is, its picture and its depth, 56 bytes each, into the GPU's memory. Then it sorts the sprites into the order they're drawn in, by a key made of the blend, the depth and the entity's slot. Nothing is kept from the frame before, so a sprite that moves costs the same as one that stands still. For each tile map that the camera sees, it writes 104 bytes: where the map is, and which of its cells are seen.
- **Drawing makes no garbage.** While the [profiler](15-profiler.md) records, writing the sprites is the block `Sprites`, sorting them is `Draw order`, and finding and drawing the tile maps' cells is `Tile maps`.

## Performance goals

Each goal is the longest that a part may take in one frame, on a Mac with an Apple M4, with Zero C#, for a world of 10,000 sprites that all move:

| Block | Goal, in milliseconds | What it is |
|---|---|---|
| `WorldTransformUpdating` | 0.5 | 10,000 entities with a parent are placed in the world, in a step |
| `Sprites` | 1 | 10,000 sprites are written into the GPU's memory |
| `Draw order` | 0.3 | 10,000 sprites are sorted, and the order is copied into the GPU's memory |
| `Tile maps` | 0.2 | The cells that the camera sees are found and drawn, for every tile map, whatever its size |

The sprites are drawn with at most two draws, one for each blend, and each tile map with one.

`examples/Orbits` is the world that the sprites' goals are measured with, and `dotnet run --project src/cs/examples/Orbits` runs it: a sun with its glow and 100 planets as its children, and 99 moons under each planet. That's 10,002 sprites, of which 10,001 have a parent, and the 10,000 planets and moons move in each step. The glow and 10 of each planet's moons are blended, 1,001 sprites. Its `Goals.cs` gives the goals to the [profiler](15-profiler.md#goals).

To measure it, build it with Zero C# and run it, from the repository's root:

```bash
dotnet run --project src/cs/production/tools/Assetyard -- cook src/cs
dotnet build src/cs/examples/Orbits -c Release -p:IsZeroCSharp=true
artifacts/zero-cs/bin/Examples.Orbits/release/Examples.Orbits
```

Then open the [in-game editor](13-in-game-editor.md) with F1, and press Start in its Performance section. The `over` column says in how many frames each block took longer than its goal.

`Tile maps` is measured with [arenaOS](../03-working-on-dna/06-arenaos.md#measuring-it), whose walls are a tile map of 80 by 45 cells, in front of a backdrop of 256 by 256.

## What it measured

With Zero C#, on a Mac with an Apple M4, without a window, started with `taskpolicy -a`, as [TEST-7](../03-working-on-dna/02-handbook.md#testing) says, in 3,600 frames of one step each. The times are in milliseconds:

| Block | Goal | On average | The slowest of 240 frames | Frames over the goal |
|---|---|---|---|---|
| `WorldTransformUpdating` | 0.5 | 0.16 | 0.17 | 0 |
| `Sprites` | 1 | 0.04 | 0.05 | 0 |
| `Draw order` | 0.3 | 0.16 | 0.19 | 0 |

A frame took 0.58 milliseconds on average, of which the example's own system, which moves the planets and moons, took 0.19. In two more runs, each block's times were the same to within 0.02 milliseconds.

- **The order is sorted by a radix sort,** [`Sorting.SortByKey`](05-collections.md#sorting) with scratch memory. With the heapsort, `Draw order` took 0.52 milliseconds on average, and was over its goal in every frame.
- **Other programs make the draw order go over.** In two runs beside builds and games that kept the Mac's cores busy, `Draw order` took 0.18 milliseconds on average, and was over its goal in 29 and 74 frames. `WorldTransformUpdating` was over in 0 and 1.
- **How long the GPU takes to draw them isn't measured yet,** so it has no goal.

`Tile maps` was measured with arenaOS, the same way, in 3,700 frames with 10,000 bullets, beside another checkout's work, with a load average of 4 to 6. The times are in milliseconds:

| Tile maps | On average | The slowest of 240 frames | Frames over the goal |
|---|---|---|---|
| arenaOS's two, in six runs | 0.0006 | 0.001 to 0.007 | 0 |
| The same, with the backdrop 4,096 by 4,096 cells, then 16,384 by 16,384, in a run of each | 0.001 | 0.001 | 0 |
| 64, the most a renderer draws, each 256 by 256, in three runs | 0.02 to 0.03 | 0.03 to 0.04 | 0 |

- **A map's size doesn't count.** Only the 3,600 or so cells that the camera sees are drawn, of 65,536, of 16 million, or of 268 million.
- **A frame took as long with the tile maps as without them:** 0.51 to 0.52 milliseconds on average with arenaOS's two, and 0.51 to 0.56 with neither drawn, in three runs of each.
- **With 64 tile maps, the game waited for the GPU.** A frame took 1.35 to 1.44 milliseconds on average, of which `Game.BeginFrame` waited 0.39 to 0.49, and the other blocks took up to twice as long as with two. The GPU's own time has no goal yet, as above.
