# DNA Graphics & Compute

DNA Graphics & Compute follows the ideas of [NoGraphicsAPI](https://github.com/sebbbi/NoGraphicsAPI) (MIT), in C#, without its code:

- The game allocates GPU heaps (`GpuDevice.CreateHeap`) and partitions them itself. A heap has a CPU address to write through and a GPU address that shaders read through.
- Each draw and each compute takes one GPU address, of a struct that the game writes: the shader's arguments. Shaders read everything else, such as vertices, through the GPU addresses in it. There are no vertex layouts and no descriptor sets.
- Synchronization is a timeline (`GpuTimeline`). The GPU signals it with a value when it's done with a submission, and the game waits for that before it reuses a command pool.

## Initializing

[`Game.Run`](01-game.md) does this for a game, and `Modules.Initialize` does it without one. Without them, initialize the memory first, then the input, then the display, then the GPU, and shut them down in the opposite order.

`Display.Initialize` opens the window, `Display.Window`. A game that draws without a window doesn't need the display.

## GPU objects

Heaps, textures, samplers, pipelines, timelines and command pools are [ids](05-collections.md#object-pools), and so is a window. A copy is the same object, and `IsAlive` tells whether it's still there:

- After `Destroy()`, no copy is alive. Destroying an object again does nothing. Using it for anything else ends the game, and the [log](07-logging.md) says why.
- `Destroy()` doesn't wait for the GPU. Wait until it's done with an object first, with a timeline or `GpuDevice.WaitIdle`.
- A swapchain frame's `RenderTarget` is alive until `GpuDevice.SubmitAndPresent` presents the frame. Ask for it again each frame.
- `GpuDevice.Shutdown` destroys the objects that are left.
- Any thread can make and destroy objects, such as to load textures while the game draws. Don't destroy one while another thread uses it.
- Use a command pool and its commands on one thread at a time, and acquire and present frames on one thread. Initialize the GPU and shut it down while no other thread uses it.
- There can be 1,024 heaps, 16,384 textures, 4,096 render pipelines, 4,096 compute pipelines, 256 timelines and 256 command pools at once. Making one more returns `ErrorCode.OutOfRange`.

## A shader's arguments

A shader is a function, and its arguments are one struct with everything that it needs. The game writes the struct into a heap, and gives its address to `Draw`, `DrawIndexed` or `Compute`:

```csharp
[StructLayout(LayoutKind.Sequential)]
internal struct Cube
{
    public Matrix4x4 ModelToScreen;
    public GpuSpan<CubeVertex> Vertices;
}

heap.Get<Cube>(argumentsOffset) = new Cube
{
    ModelToScreen = modelToScreen,
    Vertices = heap.GetGpuSpan<CubeVertex>(verticesOffset, vertexCount)
};
commands.Draw(heap.GpuAddressAt(argumentsOffset), vertexCount);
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
- To change an item, read it, change it and write it back whole, as `examples/Particles` does.
- Don't change the arguments while the GPU may still read them. The `Sprite` and `Cubes` examples keep two copies, and write to them in turn.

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
    Format = GpuFormat.Rgba8Srgb,
    HasMipmaps = true
};
var image = GpuDevice.CreateTexture(textureOptions).Value;

commands.CopyToTexture(heap, pixelsOffset, image);
commands.GenerateMipmaps(image);

var pixelated = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Nearest }).Value;

heap.Get<Sprite>(argumentsOffset) = new Sprite
{
    Image = image.GpuId,
    Pixelated = pixelated.GpuId
};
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
- **A texture from a file:** `GpuTexture.ReadFromFile("Characters/Player.texture"u8)` makes one from an image that [Assetyard cooked](09-assets.md#raw-and-cooked), with its pixels and without mipmaps.
- **Pixels** come from a heap: 4 bytes each, row after row from the top, with nothing between the rows. Until the GPU is done with the copy, don't change them or destroy the heap. What's in a texture before its first copy is undefined.
- **Formats:** use `Rgba8Srgb` for images, and `Rgba8Unorm` for numbers that aren't colors, such as a mask.
- **Mipmaps** are smaller versions of an image, for when it's drawn small. `GenerateMipmaps` makes them from the full size, so call it after each copy.
- **Render textures,** from `GpuDevice.CreateRenderTexture`, have a `GpuId` too. Draw to one in a render pass, then sample it in a later one. A swapchain frame's `RenderTarget` is only for drawing to.
- **Waiting:** the GPU finishes copies and mipmaps before later draws sample the texture, and finishes drawing to a render texture before later fragment shaders sample it. Vertex shaders don't wait for a render texture.
- Copy and generate mipmaps outside a render pass. A texture can be up to 16,384 pixels wide and high.

`examples/Sprite` draws an image this way.

## Depth

With a depth texture, what's near hides what's behind it, in whatever order it's drawn:

```csharp
var depth = GpuDevice.CreateRenderTexture(width, height, GpuFormat.Depth32Float).Value;

var pipelineOptions = new GpuRenderPipelineOptions
{
    Shader = shader,
    VertexEntryPoint = "vertexMain"u8,
    FragmentEntryPoint = "fragmentMain"u8,
    ColorFormat = GpuFormat.Bgra8Srgb,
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
- **We recommend near at 1 and far at 0,** known as reversed depth, so that far surfaces flicker less. Use `GpuCompare.Greater`, and leave `ClearDepth` at 0. The matrices from `Matrix4x4.CreatePerspectiveFieldOfView` have near at 0: `examples/Cubes` shows how to turn them around.
- **For near at 0 and far at 1,** set `ClearDepth` to 1 and use `GpuCompare.Less`. If you forget `ClearDepth`, nothing is drawn, and the [log](07-logging.md) says why.
- **The size** has to be the same as the `ColorTarget`'s, so make a new depth texture when the window's size changes. Call `GpuDevice.WaitIdle` before you destroy the old one.
- **Each render pass** clears the depth, and doesn't keep it afterwards unless `IsDepthKept` is true. One depth texture is enough for all frames.
- **A later render pass can read a kept depth.** Give the depth texture's `GpuId` to its shader, as a `Texture2D<float>.Handle`, and read it with `Load`. Keeping the depth costs memory bandwidth, so keep it only when a shader reads it.
- **A pipeline** without `DepthCompare` and `IsDepthWritten` draws over everything, such as for a menu. For things you can see through, set `DepthCompare` but not `IsDepthWritten`, and [blend](#blending) them.

## Blending

A pipeline replaces the colors that are in the render target. With `Blend` in its options, it mixes its colors with them:

- **`GpuBlend.Alpha`** mixes by the alpha that the fragment shader returns: 1 covers what's there, 0 leaves it, and 0.5 is half of each. The shader returns its color as it is, not multiplied by its alpha.
- **The order matters.** What's drawn later mixes with what was drawn before it, so draw what you can see through last, from far to near.

## Shadows

A shadow map is the depth of what the light sees. Draw it in a render pass with only a `DepthTarget`, which has its own size, and keep its depth:

```csharp
var shadowMap = GpuDevice.CreateRenderTexture(2048, 2048, GpuFormat.Depth32Float).Value;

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

- **A pipeline without a `ColorFormat`** only draws depth, and doesn't need a `FragmentEntryPoint`. It can only be bound in a render pass without a `ColorTarget`, and a pipeline with a `ColorFormat` only in one with a `ColorTarget`. Otherwise its draws are skipped, and the log says why.
- **A render pass without a `ColorTarget`** has to set `IsDepthKept`, or the log says that its depth is lost.
- **A later render pass** finds where each pixel is in the light's view, and compares its depth with the shadow map's through a sampler with a `DepthCompare`. In the shader, the sampler is a `SamplerComparisonState.Handle`:

```csharp
var comparison = GpuDevice.CreateSampler(new GpuSamplerOptions { DepthCompare = GpuCompare.GreaterOrEqual }).Value;
```

```slang
float light = scene.shadowMap.SampleCmpLevelZero(scene.comparison, coordinate, depthSeenByTheLight);
```

`light` is 1 where the comparison holds, so where nothing is nearer to the light, and 0 in the shadow. With reversed depth, that's `GreaterOrEqual`. With a `Linear` filter, it's the share of the 4 nearest pixels that are lit, which softens the shadow's edges.

## Indexed draws

The triangles of a model share corners. With indexes, each corner is in memory once, and 3 indexes make a triangle:

```csharp
commands.DrawIndexed(heap.GpuAddressAt(argumentsOffset), heap.GpuAddressAt(indicesOffset), indexCount, GpuIndexFormat.UInt16);
```

- The indexes are in a heap, and have to start at a multiple of their size.
- The shader gets each index as its `SV_VertexID`, and reads the vertex through its arguments.
- Use `UInt16` for models with up to 65,535 vertices, and `UInt32` for larger ones.

## Instances

To draw the same model many times, such as trees or cubes, draw it once with an instance count:

```csharp
commands.DrawIndexed(
    heap.GpuAddressAt(argumentsOffset),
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

The [Cubes](../../src/cs/examples/Cubes) example draws its two cubes this way.

## Compute

A compute shader runs many times at once on the GPU, and writes its results through its arguments. The game chooses how many times:

```csharp
var pipelineOptions = new GpuComputePipelineOptions
{
    Shader = shader,
    EntryPoint = "moveParticle"u8,
    GroupWidth = 64
};
var moveParticles = GpuDevice.CreateComputePipeline(pipelineOptions).Value;

commands.Compute(moveParticles, heap.GpuAddressAt(argumentsOffset), particleCount);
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

`examples/Particles` moves and draws its particles this way.

## Where it runs

The graphics API is chosen when the game is built, not while it runs. `GpuApi` in the project file, or `-p:GpuApi=` on the command line, names it, and `GpuDevice.Api` says which one a game was built with:

- **`Metal`** is the default for macOS. Building for another platform with it is an error. It needs macOS 27 or newer and a Metal 4 GPU (Apple silicon).
- **`Vulkan`** is the default for Windows and Linux. It needs Vulkan 1.3, and Vulkan's loader, which comes with the GPU's driver. On Linux, it draws and computes without a window, and writes [images of the frames](01-game.md#images-of-the-frames).
- **`WebGpu`** is the default for a browser (`-p:ZeroTarget=wasm`), and only there. A shader's arguments have to start at a multiple of 256 bytes.
  - It has no mipmaps, indexed draws or compute yet. A render texture is `Bgra8Srgb` or `Depth32Float`.
  - A shader can read one depth texture: the last one that was kept with `IsDepthKept`.
  - There can be 15 textures and 4 samplers at once, and render textures count too, except for depth. A shader can only `Sample` and `SampleLevel` a `Texture2D<float4>.Handle`, and `Load` a `Texture2D<float>.Handle`.
- **`None`** is a game without a GPU, for tests, CI and AI tools. It's never the default. Everything works and is checked as with a GPU, but nothing is drawn or computed. `ReadPixels` gives zeros, and a window stays empty.

The default is for the platform that a game is built for: the computer that builds it, or another one named with `ZeroTarget` or `RuntimeIdentifier`, such as `-p:ZeroTarget=linux-x64`.

- **Without what the API needs,** `GpuDevice.Initialize` returns `ErrorCode.NotSupported`.
- **For code that has to differ,** `DNA_GPU_METAL`, `DNA_GPU_VULKAN`, `DNA_GPU_WEBGPU` or `DNA_GPU_NONE` is defined.
- **To build with Zero C# for Vulkan,** Windows needs `vulkan-1.lib` from the [Vulkan SDK](https://vulkan.lunarg.com), with `VULKAN_SDK` set as its installer does. Linux needs the loader installed, such as Ubuntu's `libvulkan1`.
- **On a Mac, Vulkan is only for developing and testing DNA.** Install the [Vulkan SDK](https://vulkan.lunarg.com/sdk/home) with its system global installation, not Homebrew's Vulkan packages. A game for the Mac uses Metal.
- **Vulkan's validation layer** is turned on when checks are on and it's installed. What it finds is logged as warnings and errors that start with `Vulkan:`.

## Shaders

Shaders are written in [Slang](https://shader-slang.org), in `.slang` files in the game's `Assets/Raw` folder, such as `Assets/Raw/Shaders/Cube.slang`. [Assetyard](09-assets.md) cooks each one for the game's graphics API into `Shaders/Cube.shader`, and the game reads it with `GpuShader.ReadFromFile`:

```csharp
var shader = GpuShader.ReadFromFile("Shaders/Cube.shader"u8);
var pipelineOptions = new GpuRenderPipelineOptions
{
    Shader = shader,
    VertexEntryPoint = "vertexMain"u8,
    FragmentEntryPoint = "fragmentMain"u8,
    ColorFormat = GpuFormat.Bgra8Srgb
};
var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
shader.Destroy();
```

- **slangc,** Slang's compiler, has to be on the `PATH` to [cook shaders](09-assets.md#when-it-cooks) for a GPU, or to publish a game with one. Get it from [Slang's releases](https://github.com/shader-slang/slang/releases): Homebrew's `slang` is a different program.
- **`GpuShader.FromBytes`** makes a shader from bytes the game already has, such as a shader in its code.
- **A shader that can't be read** is logged as an error, and making a pipeline with it returns an error. With `GpuApi` `None`, the pipeline is made anyway, and the logged error is how you find out.
- **Making a pipeline** returns `ErrorCode.NotParsed` for a shader that the graphics API doesn't take, and `ErrorCode.NotFound` for a name that isn't in the shader. For Vulkan, a fragment function has to return on every path, also after `discard`.
- **The pipeline keeps what it needs,** so call the shader's `Destroy` once the pipelines that use it are made.
- **A game that's built** [reloads its shaders](09-assets.md#watching-while-a-game-runs) when they're cooked again.
- **`Dna.slang`** is included with `#include "Dna.slang"`. It has `DNA_ARGUMENTS`, and defines `DNA_GPU_METAL` or `DNA_GPU_VULKAN`, as in C#.
- **Matrices** are column-major, as in Metal: write `mul(matrix, vector)`, and put a `Matrix4x4` in the arguments as it is.
