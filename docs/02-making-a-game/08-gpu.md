# DNA Graphics & Compute

DNA Graphics & Compute follows the ideas of [NoGraphicsAPI](https://github.com/sebbbi/NoGraphicsAPI) (MIT), in C#, without its code:

- The game allocates GPU heaps (`Gpu.CreateHeap`) and partitions them itself. A heap has a CPU address to write through and a GPU address that shaders read through.
- Each draw and each compute takes one GPU address, of a struct that the game writes: the shader's arguments. Shaders read everything else, such as vertices, through the GPU addresses in it. There are no vertex layouts and no descriptor sets.
- Synchronization is a timeline (`GpuTimeline`). The GPU signals it with a value when it's done with a submission, and the game waits for that before it reuses a command pool.

## Initializing

[`App.Run`](01-game.md) does this for a game, and `Modules.Initialize` does it without one. Without them, initialize the memory first, then the input, the display, the audio and the GPU, and shut them down in the opposite order.

`Display.Initialize` opens the window, `Display.Window`. A game that draws without a window doesn't need the display.

## GPU objects

Heaps, textures, samplers, pipelines, timelines and command pools are [handles](05-collections.md#pools), and so is a window. A copy is the same object, and `IsAlive` tells whether it's still there:

- After `Destroy()`, no copy is alive. Destroying an object again does nothing. Using it for anything else ends the game, and the [log](07-logging.md) says why.
- `Destroy()` doesn't wait for the GPU. Wait until it's done with an object first, with a timeline or `Gpu.WaitIdle`.
- A swapchain frame's `RenderTarget` is alive until `Gpu.SubmitAndPresent` presents the frame. Ask for it again each frame.
- `Gpu.Shutdown` destroys the objects that are left.
- Any thread can make and destroy objects, such as to load textures while the game draws. Don't destroy one while another thread uses it.
- Use a command pool and its commands on one thread at a time, and acquire and present frames on one thread. Initialize the GPU and shut it down while no other thread uses it.
- There can be 1,024 heaps, 16,384 textures, 4,096 render pipelines, 4,096 compute pipelines, 256 timelines and 256 command pools at once. Making one more returns `ErrorCode.OutOfRange`.

## A shader's arguments

A shader is a function, and its arguments are one struct with everything that it needs. The game writes the struct in the frame's GPU memory, and gives its address to `Draw`, `DrawIndexed` or `Compute`:

```csharp
[StructLayout(LayoutKind.Sequential)]
internal struct Cube
{
    public Matrix4x4 ModelToScreen;
    public GpuSpan<CubeVertex> Vertices;
}

var cube = new Cube
{
    ModelToScreen = modelToScreen,
    Vertices = heap.GetGpuSpan<CubeVertex>(verticesOffset, vertexCount)
};
var arguments = commands.MemoryGpu.CreateArguments(cube);
if (arguments.IsAlive)
{
    commands.Draw(arguments.GpuAddress, vertexCount);
}
```

A `GpuSpan<T>` is items in a heap that a shader can read and write: their GPU address and their `Count`. The shader declares the same struct, and `DNA_ARGUMENTS` names its arguments:

```slang
#include "Dna.slang"

struct Cube
{
    float4x4 modelToScreen;
    GpuSpan<CubeVertex> vertices;
};

DNA_ARGUMENTS(Cube, cube);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    CubeVertex cubeVertex = cube.vertices[vertexIndex];
```

- All the shader functions in a file get the same arguments. Put a shader that needs other arguments in a file of its own.
- Both structs need the same fields in the same order. Nothing checks this, and a difference gives wrong images instead of an error.
- Use `Vector4` and `float4` in the arguments, not `Vector3` and `float3`, which don't take the same room there. What the arguments point to, such as vertices, is laid out as in C#.
- A shader gets how many items a span has from its `count`. Nothing stops it from reading or writing past the end.
- To change an item, read it, change it and write it back whole.

### The frame's GPU memory

What the GPU needs for one frame goes in `commands.MemoryGpu`, which is also `frame.MemoryGpu`. What it needs for longer, such as a model's vertices, goes in a heap:

```csharp
var places = commands.MemoryGpu.CreateArray<Vector4>(treeCount);
WritePlaces(places.AsSpan());
var forest = new Forest { Places = places.GetGpuSpan() };
```

- Each frame has its own, and the GPU is done with it before it's used again. Don't keep an array or its address for the next frame.
- Don't change what's in a heap while the GPU may still read it. What changes each frame goes in the frame's memory.
- An array starts with what was there before, so write all of it.
- It holds 4 MB, or 2 MB in a browser, unless `AppOptions.FrameMemoryGpuBytes` says otherwise. When something doesn't fit, `IsAlive` is `false`, and the log says so once. Then leave out what needs it.
- Without `App.Run`, `Gpu.CreateCommandPool` takes the size, and the command pool's `Reset` empties the memory.

## Viewports

A viewport is the rectangle of the render target that's drawn on, in pixels from its top left. A render pass starts with the whole target, and `SetViewport` changes it for the draws after it:

```csharp
var leftHalf = new GpuViewport { Size = new Vector2(renderTarget.Width / 2, renderTarget.Height) };
commands.SetViewport(leftHalf);
commands.SetViewport(GpuViewport.Create(renderTarget));
```

An image is made as large as the viewport, and nothing is drawn outside it. `GpuViewport.Create` gives a whole texture's. `ClearColor` still clears the whole target.

## Textures

A shader gets a texture in its arguments, like everything else it reads. There's nothing to bind:

```csharp
var textureOptions = new GpuTextureOptions
{
    Width = 256,
    Height = 256,
    Format = GpuPixelFormat.Rgba8Srgb,
    HasMipmaps = true
};
var image = Gpu.CreateTexture(textureOptions).Value;

commands.CopyToTexture(heap, pixelsOffset, image);
commands.GenerateMipmaps(image);

var pixelated = Gpu.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Nearest }).Value;

var sprite = new Sprite
{
    Image = image.GpuId,
    Pixelated = pixelated.GpuId
};
var arguments = commands.MemoryGpu.CreateArguments(sprite);
```

`GpuId` is a `ulong` in C#. In the shader's struct, a texture's is a `Texture2D<float4>.Handle`, and a sampler's is a `SamplerState.Handle`:

```slang
struct Sprite
{
    Texture2D<float4>.Handle image;
    SamplerState.Handle pixelated;
};

float4 color = sprite.image.Sample(sprite.pixelated, textureCoordinate);
```

- **Samplers** say how a shader reads a texture between its pixels and past its edges. Make a few when the game starts and keep them: there can be 1,024 at once.
  - `Filter` is `Nearest` for sharp pixels, or `Linear` to blend them.
  - `MipmapFilter` is `None` to read only the full size, or `Nearest` or `Linear` to read the mipmaps.
  - `Wrap` is `Clamp`, `Repeat` or `Mirror`.
- **A texture from a file:** `GpuTexture.ReadFromFile("characters/player.texture"u8)` makes one from an image that [Assetyard cooked](09-assets.md#raw-and-cooked), with its pixels and without mipmaps.
- **Pixels** come from a heap: 4 bytes each, row after row from the top, with nothing between the rows. Until the GPU is done with the copy, don't change them or destroy the heap. What's in a texture before its first copy is undefined.
- **Formats:** use `Rgba8Srgb` for images, and `Rgba8Unorm` for numbers that aren't colors, such as a mask. A render texture can have `Rgba16Float`, which keeps colors brighter than white and takes twice the memory. It's only drawn to and sampled.
- **Mipmaps** are smaller versions of an image, for when it's drawn small. `GenerateMipmaps` makes them from the full size, so call it after each copy.
- **Render textures,** from `Gpu.CreateRenderTexture`, have a `GpuId` too. Draw to one in a render pass, then sample it in a later one. A swapchain frame's `RenderTarget` is only for drawing to.
- **Waiting:** the GPU finishes copies and mipmaps before later draws sample the texture, and finishes drawing to a render texture before later fragment shaders sample it. Vertex shaders don't wait for a render texture.
- Copy and generate mipmaps outside a render pass. A texture can be up to 16,384 pixels wide and high.

## Depth

With a depth texture, what's near hides what's behind it, in whatever order it's drawn:

```csharp
var depth = Gpu.CreateRenderTexture(width, height, GpuPixelFormat.Depth32Float).Value;

var pipelineOptions = new GpuRenderPipelineOptions
{
    Shader = shader,
    VertexEntryPoint = "vertexMain"u8,
    FragmentEntryPoint = "fragmentMain"u8,
    ColorFormat = GpuPixelFormat.Bgra8Srgb,
    DepthCompare = GpuCompare.Greater,
    IsDepthWritten = true
};

var renderPass = new GpuRenderPass
{
    ColorTarget = renderTarget,
    ClearColor = clearColor,
    DepthTarget = depth
};
```

- **The direction is your choice.** A depth goes from 0 to 1, and `ClearDepth` and `DepthCompare` decide which end is near.
- **We recommend near at 1 and far at 0,** known as reversed depth, so that far surfaces flicker less. Use `GpuCompare.Greater`, and leave `ClearDepth` at 0. Give `Matrix4x4.CreatePerspectiveFieldOfView` the far distance first and the near one last.
- **For near at 0 and far at 1,** set `ClearDepth` to 1 and use `GpuCompare.Less`. If you forget `ClearDepth`, nothing is drawn, and the [log](07-logging.md) says why.
- **The size** has to be the same as the `ColorTarget`'s, so make a new depth texture when the window's size changes. Call `Gpu.WaitIdle` before you destroy the old one.
- **Each render pass** clears the depth, and doesn't keep it afterwards unless `IsDepthKept` is true. One depth texture is enough for all frames.
- **A later render pass can read a kept depth.** Give the depth texture's `GpuId` to its shader, as a `Texture2D<float>.Handle`, and read it with `Load`. Keeping the depth costs memory bandwidth, so keep it only when a shader reads it.
- **A pipeline** without `DepthCompare` and `IsDepthWritten` draws over everything, such as for a menu. For things you can see through, set `DepthCompare` but not `IsDepthWritten`, and [blend](#blending) them.

## Smooth edges

The edges of triangles are jagged. A multisampled render texture has 4 samples in each pixel, so they're smooth, which is known as 4× MSAA:

```csharp
var color = Gpu.CreateRenderTexture(width, height, GpuPixelFormat.Bgra8Srgb, isMultisampled: true).Value;
var depth = Gpu.CreateRenderTexture(width, height, GpuPixelFormat.Depth32Float, isMultisampled: true).Value;

var renderPass = new GpuRenderPass
{
    ColorTarget = color,
    ClearColor = clearColor,
    ResolveTarget = renderTarget,
    DepthTarget = depth
};
```

- **The `ResolveTarget`** gets the image when the render pass ends: the average of each pixel's samples. It has the `ColorTarget`'s size and format, and can be the window's render target.
- **Everything in the render pass** has to be multisampled: the `DepthTarget`, and each pipeline, with `IsMultisampled` in its options. A [`ShapeBatch`](#shapes) and [the `Ui`](10-ui.md) have that option too.
- **A multisampled texture is only drawn to.** Shaders can't read it, its depth can't be kept, and one of each is enough for all frames.
- **Only edges of triangles get smooth,** not what a fragment shader cuts out with `discard`.
- **It takes 4 times the memory,** except on a Mac, where it takes none.

## Blending

A pipeline replaces the colors that are in the render target. With `Blend` in its options, it mixes its colors with them:

- **`GpuBlend.Alpha`** mixes by the alpha that the fragment shader returns: 1 covers what's there, 0 leaves it, and 0.5 is half of each. The shader returns its color as it is, not multiplied by its alpha.
- **`GpuBlend.Add`** adds its color, times its alpha, to what's there, for light, such as fire.
- **`GpuBlend.Premultiplied`** is like `Alpha`, but the shader returns its color already multiplied by its alpha. A color with an alpha of 0 is added as light.
- **The order matters.** What's drawn later mixes with what was drawn before it, so draw what you can see through last, from far to near.

## Back faces

A pipeline draws a triangle from both sides. With `Cull = GpuCull.Back` in its options, it leaves out triangles that show their back, such as the far side of a planet, which costs the GPU less.

**A triangle's front is the side from which its corners go counterclockwise on the screen.**

## Shadows

A shadow map is the depth of what the light sees. Draw it in a render pass with only a `DepthTarget`, which has its own size, and keep its depth:

```csharp
var shadowMap = Gpu.CreateRenderTexture(2048, 2048, GpuPixelFormat.Depth32Float).Value;

var casterOptions = new GpuRenderPipelineOptions
{
    Shader = shader,
    VertexEntryPoint = "casterMain"u8,
    DepthCompare = GpuCompare.Greater,
    IsDepthWritten = true
};

var shadowPass = new GpuRenderPass
{
    DepthTarget = shadowMap,
    IsDepthKept = true
};
```

- **A pipeline without a `ColorFormat`** only draws depth, and doesn't need a `FragmentEntryPoint`. It can only be bound in a render pass without a `ColorTarget`, and a pipeline with a `ColorFormat` only in one whose `ColorTarget` has that format. Otherwise its draws are skipped, and the log says why.
- **A render pass without a `ColorTarget`** has to set `IsDepthKept`, or the log says that its depth is lost.
- **A later render pass** finds where each pixel is in the light's view, and compares its depth with the shadow map's through a sampler with a `DepthCompare`. In the shader, the sampler is a `SamplerComparisonState.Handle`:

```csharp
var comparison = Gpu.CreateSampler(new GpuSamplerOptions { DepthCompare = GpuCompare.GreaterOrEqual }).Value;
```

```slang
float light = scene.shadowMap.SampleCmpLevelZero(scene.comparison, coordinate, depthSeenByTheLight);
```

`light` is 1 where the comparison holds, so where nothing is nearer to the light, and 0 in the shadow. With reversed depth, that's `GreaterOrEqual`. With a `Linear` filter, it's the share of the 4 nearest pixels that are lit, which softens the shadow's edges.

## Indexed draws

The triangles of a model share corners. With indexes, each corner is in memory once, and 3 indexes make a triangle:

```csharp
commands.DrawIndexed(arguments.GpuAddress, heap.GpuAddressAt(indicesOffset), indexCount, GpuIndexFormat.UInt16);
```

- The indexes are in a heap, and have to start at a multiple of their size.
- The shader gets each index as its `SV_VertexID`, and reads the vertex through its arguments.
- Use `UInt16` for models with up to 65,535 vertices, and `UInt32` for larger ones.

## Instances

To draw the same model many times, such as trees or cubes, draw it once with an instance count:

```csharp
commands.DrawIndexed(
    arguments.GpuAddress,
    heap.GpuAddressAt(indicesOffset),
    indexCount,
    GpuIndexFormat.UInt16,
    treeCount);
```

`Draw` takes one too. The shader runs for every vertex of every instance, and gets the instance's number, from 0, as its `SV_InstanceID`. Its arguments have a span with what is different about each one:

```slang
struct Tree
{
    float4x4 modelToScreen;
};

struct Forest
{
    GpuSpan<Tree> trees;
    GpuSpan<TreeVertex> vertices;
};

DNA_ARGUMENTS(Forest, forest);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID, uint instanceIndex : SV_InstanceID)
{
    Tree tree = forest.trees[instanceIndex];
    TreeVertex treeVertex = forest.vertices[vertexIndex];
    ...
}
```

- A draw without an instance count is one instance, and an instance count of 0 draws nothing.
- What's different about an instance can be a texture's `GpuId` too, as a `Texture2D<float4>.Handle` in the instance's struct, so instances with different images are one draw.

## Compute

A compute shader runs many times at once on the GPU, and writes its results through its arguments. The game chooses how many times:

```csharp
var pipelineOptions = new GpuComputePipelineOptions
{
    Shader = shader,
    EntryPoint = "moveParticle"u8,
    GroupWidth = 64
};
var moveParticles = Gpu.CreateComputePipeline(pipelineOptions).Value;

commands.Compute(moveParticles, arguments.GpuAddress, particleCount);
```

Each run gets its own index, from 0:

```slang
struct ParticleCloud
{
    GpuSpan<Particle> particles;
    float stepSeconds;
};

DNA_ARGUMENTS(ParticleCloud, cloud);

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void moveParticle(uint3 position : SV_DispatchThreadID)
{
    uint index = position.x;
    if (index < cloud.particles.count)
    {
        Particle particle = cloud.particles[index];
        particle.position += particle.velocity * cloud.stepSeconds;
        cloud.particles[index] = particle;
    }
}
```

- **Groups:** the GPU runs a shader in groups, and `GroupWidth` is how many runs are in one. Use 64 if you don't know what to choose. A pipeline without a `GroupWidth` is an error, and so are groups of more than 1,024.
- **In the shader,** write `numthreads(dnaGroupWidth, dnaGroupHeight, 1)`, so the sizes are only written in C#.
- **The count is rounded up** to whole groups, so the shader can run more often than you asked for. Check the index against the span's `count`, as above. Without the check, the shader writes past the end.
- **Images:** for a shader that runs once for each pixel, call `Compute` with a width and a height, and set `GroupHeight` too. Groups of 8 by 8 work well. The index's `xy` is the pixel then.
- **Waiting:** a `Compute` can read what the one before wrote, and a draw can read what it wrote. On the CPU, read the results from the heap after the timeline says that the GPU is done.
- Call `Compute` outside a render pass.

A compute shader can also write a texture that was created with `IsWrittenByShaders`. Its format has to be `Rgba8Unorm`. The arguments take its `GpuId`, as for a texture that's read, and the shader declares it as a `WTexture2D<float4>.Handle`:

```slang
image.Store(position, color);
```

## Shapes

A `ShapeBatch` draws rectangles, circles, ellipses, lines, paths, triangles, polygons, stars, arcs and pies with smooth edges. A shape is flat, and lies on a plane that can be anywhere in the world:

```csharp
var batchOptions = new ShapeBatchOptions
{
    ColorFormat = GpuPixelFormat.Bgra8Srgb,
    DepthCompare = GpuCompare.Greater
};
var shapes = ShapeBatch.Create(batchOptions).Value;

var ring = new ShapeOptions
{
    BorderColor = new Color(255, 255, 255, 128),
    BorderWidth = 2
};
var plane = shapes.AddPlane(planeToWorld);
shapes.AddCircle(plane, Vector2.Zero, 10, ring);
var drawer = shapes.CreateFrameDrawer(
    worldToClip,
    imageSize,
    frame.MemoryCpu,
    frame.MemoryGpu);

drawer.Draw(commands);
```

- **Add the planes, gradients, clips, layers and shapes again for each drawer,** because `CreateFrameDrawer` forgets them.
- **A drawer is for its own frame only.** A [draw job](01-game.md#drawing-beside-the-next-update) can draw with it while the next frame adds its shapes.
- **`imageSize`** is the size of what's drawn into: the viewport's, if there is one.
- **Colors** are in sRGB, as a `ClearColor` is.
- **A gradient** goes from one color to another. `AddGradient` takes a `ShapeGradientOptions` and returns what a shape's `Gradient` or `BorderGradient` takes in place of its color. Many shapes can have the same one.
  - `Kind` is its shape: linear, radial, conical, a square, a cross or a spiral. A conical one turns once around its `Start`, and starts towards its `End`. A spiral always repeats, and its `End` says how far apart its windings are.
  - `Start` and `End` are on the plane. With `IsOnShape`, they're from the shape's middle, and turn with its `Rotation`.
  - `Repeat` says what's past the `End`: the last color, the gradient again, or the gradient back and forth. With `MirrorSmooth`, there's no crease where it turns back.
  - `AddGradient` also takes `ShapeGradientStop`s: the colors between the first and the last. Their `Position` is from 0 to 1, in order. Two at the same `Position` make a hard edge.
- **A `default` plane** is the world's X and Y.
- **Angles** are in radians, from the plane's X towards its Y. `Rotation` turns any shape around its center.
- **`AddPolygon`** draws a triangle, hexagon or other shape with equal sides. Its `radius` is from its center to a corner, and one corner points along the plane's Y, as a star's point does.
- **A `cornerRadius`** makes corners round, until the shape is a circle. `ShapeCorners` gives a rectangle a radius, or a cut, for each corner. Its top is where Y is largest.
- **`AddPath`** draws a line through many points. A `ShapePathPoint` has a width and a join of its own, and the line narrows or widens evenly to the next one. `ShapePathOptions` says how its corners and ends look, and whether it's closed. Each of its segments counts as a shape in `MaximumShapeCount`, and a path that doesn't fit is left out whole.
- **`Dash`** draws a line, a path, an arc or a shape's border as dashes. A `ShapeDash` has a `Length` and a `GapLength` in the plane's units, along the line's middle or the shape's outline.
  - A dash's ends are round, and reach into the gaps, or flat. The line's own ends don't change. A `Length` of 0 with round ends makes dots.
  - An `Offset` of 1 moves the dashes by a dash and a gap, so a growing one makes them run along the path.
  - The lengths change to fit, so that without an `Offset` the line starts and ends with a whole dash. `ShapeDashFit.Exact` keeps them as they are, except on a closed path, a whole circle or a border.
- **`Blur`** makes a rectangle, circle, ellipse or line soft, with its border. It's the blur's standard deviation in the plane's units, and reaches about three times as far past the shape's edge. It can't have a `Dash` too.
  - For a shadow or a glow, add a blurred copy of the shape before the shape itself.
  - Any other shape can be blurred in a layer.
- **`EdgePixels`** is how many pixels an edge fades over, half of them inside the shape. Without it, that's one. A tiny one, such as 0.01, makes a hard edge. A `ShapeClipOptions` has it too, and a shape with a `Blur` can't.
- **`Clip`** leaves out what's outside a rectangle. `AddClip` takes its center, its size and a `ShapeClipOptions`, and returns what a shape's `Clip` takes. Many shapes can have the same one.
  - `CornerRadii` makes its corners round, and a square with large ones is a circle. `Rotation` turns it around its center.
  - `Inside` is another clip. Only what's in both is drawn.
  - `IsInverted` leaves out what's inside the clip instead, like a hole.
  - A clip on another plane is like a window that the shape is seen through.
- **`BeginClip`** makes a clip from shapes. What's added until `EndClip` isn't drawn, but is the clip that `EndClip` returns:

  ```csharp
  shapes.BeginClip();
  shapes.AddStar(plane, Vector2.Zero, 10, 5, 5, 1, filled);
  var star = shapes.EndClip();
  ```

  - The color of its shapes doesn't matter, only how opaque they are. One that's half see-through lets half through.
  - It takes a `ShapeClipDrawnOptions`, with an `Inside` and an `IsInverted`.
  - It needs the drawer's `DrawLayers`, as a layer does, and a batch without a `DepthCompare`.
  - Only shapes can be in it, not a layer or another `BeginClip`. Their `Clip` has to be from `AddClip`, and not inside a drawn one.
  - All of them can together be as large as two images at most. What has one that doesn't fit is left out.
- **A layer** draws shapes as one image, so that they fade together. `BeginLayer` takes its opacity, and what's added until `EndLayer` is in it:

  ```csharp
  shapes.BeginLayer(opacity: 0.5f);
  shapes.AddCircle(plane, Vector2.Zero, 10, ring);
  shapes.EndLayer();
  ```

  - Call the drawer's `DrawLayers` before `BeginRenderPass`, and its `Draw` in the render pass.
  - A layer can be in another one, and `ShapeLayerOptions` gives it a `Clip`.
  - `BlurPixels` blurs the whole layer. It's the blur's standard deviation in pixels, and 256 at most. The layer's `Clip` cuts what's blurred.
  - `IsAdded` adds the layer's color to what's behind it, like light. With `BlurPixels`, it makes a glow.
  - For frosted glass, add what's behind a panel again in a blurred layer, with the panel as its `Clip`.
  - All layers that are equally deep can together be as large as two images at most. What doesn't fit is left out.
  - A batch with layers can't have a `DepthCompare`, and has one drawer for each render pass. End that pass before the next drawer's `DrawLayers`.
- **`ShapeBounds`** is the rectangle on its plane that a shape is in. `ShapeBounds.CreateCircle` takes what `AddCircle` does, without the plane, and the other shapes have one too. `Overlaps` says whether a shape is in another rectangle, such as the part of the plane that the camera sees.
  - The smooth edge and a width in pixels aren't in it, because the plane's units don't say how large a pixel is.
- **A see-through path** is darker where it crosses itself, but an opaque path in a see-through layer isn't. The soft edges of any path are darker there too.
- **`WidthUnit`** says whether borders, lines and paths have a width in pixels or in the plane's units. A border is inside its shape.
- **Shapes are drawn in the order they're added,** each over the ones before it, which is the painter's algorithm. A layer is drawn in its turn, as one shape. With `DepthCompare`, what's nearer hides them, but they never hide each other.
- **A ring,** which is a circle without a `Color` or a `Blur`, counts as 16 shapes in `MaximumShapeCount`.
- **A plane that's seen exactly from its side** shows nothing.

## Where it runs

A game uses its platform's graphics API, or `None` when it's started with `--no-gpu`. `Gpu.Api` says which one it uses:

- **`Metal`** is for macOS. It needs macOS 27 or newer and a Metal 4 GPU (Apple silicon).
- **`Vulkan`** is for Windows and Linux. It needs Vulkan 1.3, and Vulkan's loader, which comes with the GPU's driver. On Linux, it draws and computes without a window, and writes [images of the frames](01-game.md#images-of-the-frames).
- **`WebGpu`** is for a browser (`-p:ZeroTarget=wasm`). A shader's arguments have to start at a multiple of 256 bytes.
  - It has no mipmaps, indexed draws or compute yet. A render texture is `Bgra8Srgb`, `Rgba16Float` or `Depth32Float`.
  - A shader can read one depth texture: the last one that was kept with `IsDepthKept`.
  - There can be 15 textures and 4 samplers at once, and render textures count too, except for depth and multisampled ones. A shader can only `Sample`, `SampleLevel` and `Load` a `Texture2D<float4>.Handle`, and `Load` a `Texture2D<float>.Handle`.
- **`None`** is a game without a GPU, for tests, CI and AI tools. Everything works and is checked as with a GPU, but nothing is drawn or computed. `ReadPixels` gives zeros, and a window stays empty.

A build for [another platform](../01-start-here/01-getting-started.md#start-a-game) goes to a folder of its own, such as `artifacts/zero-cs/linux-x64`.

- **Without what the API needs,** `Gpu.Initialize` returns `ErrorCode.NotSupported`.
- **Vulkan's validation layer** is turned on when checks are on and it's installed. What it finds is logged as warnings and errors that start with `Vulkan:`.
- **Metal's validation** is turned on when the game is started with `MTL_DEBUG_LAYER=1`. It stops a game that uses Metal wrongly, and says why.

## Shaders

Shaders are written in [Slang](https://shader-slang.org), in `.slang` files in the game's `assets/raw` folder, such as `assets/raw/shaders/cube.slang`. [Assetyard](09-assets.md) cooks each one into `shaders/cube.shader`, and the game reads it with `GpuShader.ReadFromFile`:

```csharp
var shader = GpuShader.ReadFromFile("shaders/cube.shader"u8);
var pipelineOptions = new GpuRenderPipelineOptions
{
    Shader = shader,
    VertexEntryPoint = "vertexMain"u8,
    FragmentEntryPoint = "fragmentMain"u8,
    ColorFormat = GpuPixelFormat.Bgra8Srgb
};
var pipeline = Gpu.CreateRenderPipeline(pipelineOptions).Value;
shader.Destroy();
```

- **slangc,** Slang's compiler, has to be on the `PATH` to [cook shaders](09-assets.md#when-it-cooks), and to publish a game. Get it from [Slang's releases](https://github.com/shader-slang/slang/releases): Homebrew's `slang` is a different program.
- **`GpuShader.FromBytes`** makes a shader from bytes the game already has, such as a shader in its code.
- **A shader that can't be read** is logged as an error, and making a pipeline with it returns an error. With `None`, shaders aren't read, so `IsAlive` is `false`, and the pipeline is made anyway.
- **Making a pipeline** returns `ErrorCode.NotParsed` for a shader that the graphics API doesn't take, and `ErrorCode.NotFound` for a name that isn't in the shader. For Vulkan, a fragment function has to return on every path, also after `discard`.
- **The pipeline keeps what it needs,** so call the shader's `Destroy` once the pipelines that use it are made.
- **A game that's built** [reloads its shaders](09-assets.md#watching-while-a-game-runs) when they're cooked again.
- **`Dna.slang`** is included with `#include "Dna.slang"`. It has `DNA_ARGUMENTS`, and defines `DNA_GPU_METAL` or `DNA_GPU_VULKAN`.
- **Matrices** are column-major, as in Metal: write `mul(matrix, vector)`, and put a `Matrix4x4` in the arguments as it is.
