# DNA Graphics & Compute

DNA Graphics & Compute follows the ideas of [NoGraphicsAPI](https://github.com/sebbbi/NoGraphicsAPI) (MIT), in C#, without its code:

- The game allocates GPU heaps (`GpuDevice.CreateHeap`) and partitions them itself. A heap has a CPU address to write through and a GPU address that shaders read through.
- Each draw and each compute takes one GPU address, of a struct that the game writes: the shader's arguments. Shaders read everything else, such as vertices, through the pointers in it. There are no vertex layouts and no descriptor sets.
- Synchronization is a timeline (`GpuTimeline`) that the GPU signals with a value when it's done with a submission, and that the game waits for before it reuses a command pool.

## Initializing

[`Game.Run`](01-game.md) does this for a game, and `Modules.Initialize` does it without one. Without them, initialize the memory first, then the input, then the display, then the GPU, and shut them down in the opposite order. `Input.Initialize`, `Display.Initialize` and `GpuDevice.Initialize` return `ErrorCode.NotInitialized` without the memory, because it's where they keep track of events, windows and GPU objects. `Display.Initialize` opens the window, `Display.Window`, and also needs the input, because it's where the window's events go. A game that draws without a window doesn't need the display.

## GPU objects

Heaps, textures, samplers, pipelines, timelines and command pools are [ids](05-collections.md#object-pools), and so is a window. A copy is the same object, and `IsAlive` tells whether it's still there:

- After `Destroy()`, no copy is alive. Destroying an object again does nothing. Using it for anything else ends the game, and the [log](07-logging.md) says why.
- A swapchain frame's `RenderTarget` is alive until `GpuDevice.SubmitAndPresent` presents the frame. Ask for it again each frame.
- `GpuDevice.Shutdown` destroys the objects that are left. Don't keep ids from before it: after the GPU is initialized again, one could lead to a new object.
- `Destroy()` doesn't wait for the GPU. Wait until it's done with an object first, with a timeline or `GpuDevice.WaitIdle`.
- Any thread can make and destroy objects, such as to load textures while the game draws. Don't destroy one while another thread uses it, use a command pool and its commands on one thread at a time, and acquire and present frames on one thread. Initialize the GPU and shut it down while no other thread uses it.

There can be 1,024 heaps, 16,384 textures, 4,096 render pipelines, 4,096 compute pipelines, 256 timelines and 256 command pools at once. Making one more returns `ErrorCode.OutOfRange`.

## A shader's arguments

A shader is a function, and its arguments are one struct with everything that it needs. The game writes the struct into a heap, and gives its address to `Draw`, `DrawIndexed` or `Compute`:

```csharp
[StructLayout(LayoutKind.Sequential)]
internal struct Cube
{
    public Matrix4x4 ModelToScreen;
    public ulong Vertices;
}

heap.Get<Cube>(argumentsOffset) = new Cube
{
    ModelToScreen = modelToScreen,
    Vertices = heap.GpuAddressAt(verticesOffset)
};
commands.Draw(heap.GpuAddressAt(argumentsOffset), vertexCount);
```

The shader declares the same struct, where a GPU address is a pointer, and `DNA_ARGUMENTS` names its arguments:

```slang
#include "Dna.slang"

struct Cube
{
    float4x4 modelToScreen;
    CubeVertex* vertices;
};

DNA_ARGUMENTS(Cube, cube);

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    CubeVertex cubeVertex = cube.vertices[vertexIndex];
```

- Name the struct after what it describes, such as `Cube` or `Sprite`.
- All the shader functions in a file get the same arguments. Put a shader that needs other arguments in a file of its own.
- Both structs need the same fields in the same order. Nothing checks this, and a difference gives wrong pictures instead of an error. Watch out for `Vector3`: it takes 12 bytes in C#, and a `float3` takes 16 in the arguments. Use `Vector4` and `float4` there. What the arguments point to, such as vertices, is laid out as in C#.
- Don't change the arguments while the GPU may still read them. The `Sprite` and `Cubes` examples keep two copies, and write to them in turn.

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
var picture = GpuDevice.CreateTexture(textureOptions).Value;

commands.CopyToTexture(heap, pixelsOffset, picture);
commands.GenerateMipmaps(picture);

var pixelated = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Nearest }).Value;

heap.Get<Sprite>(argumentsOffset) = new Sprite
{
    Picture = picture.GpuId,
    Pixelated = pixelated.GpuId
};
```

`GpuId` is a `ulong` in C#. In the shader's struct, a texture's is a `Texture2D<float4>.Handle`, and a sampler's is a `SamplerState.Handle`:

```slang
struct Sprite
{
    Texture2D<float4>.Handle picture;
    SamplerState.Handle pixelated;
};

float4 color = sprite.picture.Sample(sprite.pixelated, textureCoordinate);
```

- **Samplers** say how a shader reads a texture between its pixels and past its edges. `Filter` is `Nearest` for sharp pixels, or `Linear` to blend them. `MipmapFilter` is `None` to read only the full size, or `Nearest` or `Linear` to read the mipmaps. `Wrap` is `Clamp`, `Repeat` or `Mirror`. Make a few when the game starts and keep them: there can be 1,024 at once.

- **Pixels** come from a heap: 4 bytes each, row after row from the top, with nothing between the rows. Until the GPU is done with the copy, don't change them or destroy the heap. What's in a texture before its first copy is undefined.
- **Formats:** use `Rgba8Srgb` for pictures, and `Rgba8Unorm` for numbers that aren't colors, such as a mask.
- **Mipmaps** are smaller versions of a picture, which keep it from flickering when it's drawn small. `GenerateMipmaps` makes them from the full size, so call it after each copy.
- **Render textures,** from `GpuDevice.CreateRenderTexture`, have a `GpuId` too. Draw to one in a render pass, then sample it in a later one. A swapchain frame's `RenderTarget` is only for drawing to.
- **Waiting:** DNA makes the GPU finish copies and mipmaps before later draws sample the texture, and finish drawing to a render texture before later fragment shaders sample it. Vertex shaders don't wait for a render texture.
- Copy and generate mipmaps outside a render pass. A texture can be up to 16,384 pixels wide and high.

`examples/Sprite` draws a picture that moves with WASD or the arrow keys, with [input events](02-input.md) and a [`GameClock`](03-time.md).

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

- **The direction is your choice.** A depth goes from 0 to 1, and `ClearDepth` and `DepthCompare` decide which end is near. Graphics APIs usually describe near as 0 and far as 1.
- **We recommend the opposite: near is 1 and far is 0.** This is known as reversed depth, and engines such as Unity and Godot use it too. Floating-point numbers are most precise close to 0, and perspective squeezes everything that's far away into a small range. With far at 0, that range gets the precision, so far surfaces flicker less. Use `GpuCompare.Greater`, and leave `ClearDepth` at 0. The matrices from `Matrix4x4.CreatePerspectiveFieldOfView` have near at 0: `examples/Cubes` shows how to turn them around.
- **For near at 0 and far at 1,** set `ClearDepth` to 1 and use `GpuCompare.Less`. If you forget `ClearDepth`, nothing is drawn, and the [log](07-logging.md) says why.
- **The size** has to be the same as the `ColorTarget`'s, so make a new depth texture when the window's size changes. Call `GpuDevice.WaitIdle` before you destroy the old one.
- **Each render pass** clears the depth, and doesn't keep it afterwards unless `IsDepthKept` is true. One depth texture is enough for all frames, because DNA makes the GPU finish one render pass's depth before the next one starts.
- **A later render pass can read a kept depth,** such as for fog, soft particles or outlines. Give the depth texture's `GpuId` to its shader, as a `Texture2D<float>.Handle`, and read it with `Load`. Keeping the depth costs memory bandwidth, so keep it only when a shader reads it.
- **A pipeline** without `DepthCompare` and `IsDepthWritten` draws over everything, such as for a menu. For things you can see through, set `DepthCompare` but not `IsDepthWritten`, and [blend](#blending) them.

## Blending

A pipeline replaces the colors that are in the render target. With `Blend`, it mixes its colors with them:

```csharp
var pipelineOptions = new GpuRenderPipelineOptions
{
    Shader = shader,
    VertexEntryPoint = "vertexMain"u8,
    FragmentEntryPoint = "fragmentMain"u8,
    ColorFormat = GpuFormat.Bgra8Srgb,
    Blend = GpuBlend.Alpha
};
```

- **`GpuBlend.Alpha`** mixes by the alpha that the fragment shader returns: 1 covers what's there, 0 leaves it, and 0.5 is half of each. The shader returns its color as it is, not multiplied by its alpha.
- **The order matters.** What's drawn later mixes with what was drawn before it, so draw what you can see through last, from far to near.
- **A render target such as `Bgra8Srgb` mixes light,** not the numbers of its colors, so half of white over black is brighter than the gray half way between them.
- The [Ui](10-ui.md) blends, for its round corners and for colors with an alpha.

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

The indexes are in a heap, like everything else. The shader gets each index as its `SV_VertexID`, and reads the vertex through its arguments. Use `UInt16` for models with up to 65,535 vertices, since it takes half the memory, and `UInt32` for larger ones. Indexes have to start at a multiple of their size.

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

`Draw` takes one too. The shader runs for every vertex of every instance, and gets the instance's number, from 0, as its `SV_InstanceID`. Its arguments point at an array with what is different about each one:

```slang
struct Tree
{
    float4x4 modelToScreen;
};

struct Forest
{
    Tree* trees;
    TreeVertex* vertices;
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

A draw without an instance count is one instance, and an instance count of 0 draws nothing. The [Cubes](../../src/cs/examples/Cubes) example draws its two cubes this way.

What's different about an instance can be a texture's `GpuId` too, as a `Texture2D<float4>.Handle` in the instance's struct, so instances with different pictures are one draw. [DNA Engine 2D](16-engine-2d.md#sprites) draws its sprites this way.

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
    Particle* particles;
    uint particleCount;
    float stepSeconds;
};

DNA_ARGUMENTS(ParticleCloud, cloud);

[shader("compute")]
[numthreads(dnaGroupWidth, dnaGroupHeight, 1)]
void moveParticle(uint3 position : SV_DispatchThreadID)
{
    uint index = position.x;
    if (index < cloud.particleCount)
    {
        cloud.particles[index].position += cloud.particles[index].velocity * cloud.stepSeconds;
    }
}
```

- **Groups:** the GPU runs a shader in groups, and `GroupWidth` is how many runs are in one. Write `numthreads(dnaGroupWidth, dnaGroupHeight, 1)`: `Dna.slang` gives the shader the pipeline's sizes there, so they're only written in C#. Use 64 if you don't know what to choose. A pipeline without a `GroupWidth` is an error, and so are groups of more than 1,024.
- **The count is rounded up** to whole groups, so the shader can run more often than you asked for. Put the count in the arguments and check the index, as above. Without the check, the shader writes past the end.
- **Pictures:** for a shader that runs once for each pixel, call `Compute` with a width and a height, and set `GroupHeight` too. Groups of 8 by 8 work well. The index's `xy` is the pixel then.
- **Waiting:** DNA makes each `Compute` wait for the GPU's earlier work, and later work wait for it. It can read what the one before wrote, and a draw can read what it wrote.
- **On the CPU,** read the results from the heap after the timeline says that the GPU is done.
- Call `Compute` outside a render pass.

A compute shader can also write a texture that was created with `IsWrittenByShaders`. Its format has to be `Rgba8Unorm`. The arguments take its `GpuId`, as for a texture that's read, and the shader declares it as a `WTexture2D<float4>.Handle`:

```slang
picture.Store(position, color);
```

`examples/Particles` moves and draws 100,000 particles that follow the mouse.

## Where it runs

It runs on macOS 27 and newer with a Metal 4 GPU (Apple silicon), and calls only the operating system: Objective-C's runtime, AppKit for the window, a `CAMetalLayer`, and Metal 4. On older versions of macOS and computers without Metal 4, `GpuDevice.Initialize` returns `ErrorCode.NotSupported`, and the GPU tests are skipped.

On Windows and Linux, it runs with Vulkan 1.3 and GPU addresses. On Windows, Vulkan draws in the game's window. On Linux, it draws and computes without a window, and writes [pictures of the frames](01-game.md#pictures-of-the-frames), because DNA can't open windows there yet. A window shows each frame at the display's refresh rate. It needs a GPU with these features of Vulkan 1.3: buffer device addresses, descriptor indexing that can update descriptors after they're bound, scalar block layout, timeline semaphores, synchronization2, dynamic rendering and maintenance4. Without them, `GpuDevice.Initialize` returns `ErrorCode.NotSupported`. Of the GPUs that have them, DNA picks a discrete one over an integrated one, and of two alike, the one that can hold more textures and samplers in one table. DNA calls Vulkan's loader directly: `vulkan-1.dll` on Windows and `libvulkan.so.1` on Linux, which come with the GPU's driver. A computer without them can't run a game built with Vulkan. A game built with Zero C# links the loader when it's built: on Windows with `vulkan-1.lib` from the [Vulkan SDK](https://vulkan.lunarg.com), with `VULKAN_SDK` set as its installer does, on Linux with `libvulkan.so.1`, which needs the loader installed where it builds, such as Ubuntu's `libvulkan1`, and on a Mac with the loader in `/usr/local/lib`. Players only need the loader. On a Mac, Vulkan runs on Metal, only for developing and testing DNA, with or without a window. macOS has no Vulkan loader of its own, so a game would have to ship the loader and a driver inside its bundle; a game for the Mac uses Metal instead. Install the [Vulkan SDK](https://vulkan.lunarg.com/sdk/home) with its system global installation, not Homebrew's Vulkan packages. It puts the loader, two drivers and the validation layer in `/usr/local`, where DNA finds them. DNA picks KosmicKrisp, Mesa's driver, over [MoltenVK](https://github.com/KhronosGroup/MoltenVK), because it holds DNA's whole table of textures and samplers, where MoltenVK holds 32 samplers and 512 textures. To test with MoltenVK, set `VK_DRIVER_FILES` to `/usr/local/share/vulkan/icd.d/MoltenVK_icd.json`.

Each call that records a command, such as a draw, skips .NET's GC transition when checks are off. When they're on, it can't, because the validation layer calls back into C# to log what it finds.

When checks are on and Vulkan's validation layer is installed, DNA turns it on, and logs what it finds as warnings and errors that start with `Vulkan:`. If the layer is installed but can't be loaded, DNA logs a warning and runs without it.

The graphics API is chosen when the game is built, not while it runs, so a game has no code for the APIs it doesn't use, and pays nothing to choose between them. `GpuApi` in the project file, or `-p:GpuApi=` on the command line, names it, and `GpuDevice.Api` says which one a game was built with:

- `Metal`, the default for macOS. Metal is only on macOS, so building for another platform with it is an error.
- `Vulkan`, the default for Windows and Linux. Also on macOS, for developing DNA.
- `None`, never the default, so it's named with `-p:GpuApi=None`: a game without a GPU, for tests, CI and AI tools. Everything works and is checked as with a GPU, but nothing is drawn or computed. Heaps are memory from the engine's budget, so their `Get` and `GetSpan` work, and `GpuAddress` is a number that's never used. Shaders aren't compiled, timelines reach each value when it's submitted, and `ReadPixels` gives zeros. With a window, the window stays empty, and frames don't wait for its display.

The default is for the platform a game is built for: the computer that builds it, or another one named with `ZeroTarget` or `RuntimeIdentifier`, such as `-p:ZeroTarget=linux-x64` on a Mac, which gets Vulkan. Each API has a folder in `Gpu/`, `Gpu/Metal/`, `Gpu/Vulkan/` and `Gpu/None/`, with a static class `GpuBackend` that has the same functions in each, and only that folder's files are built: a game has no code for the APIs it doesn't use, and a game built with `None` doesn't link Metal. `GpuDevice`, `GpuCommands` and the other types keep the objects, check what the game asks, and call `GpuBackend`. For code that has to differ, `DNA_GPU_METAL`, `DNA_GPU_VULKAN` or `DNA_GPU_NONE` is defined.

The tests that look at what the GPU drew or computed are skipped with `None`; the others, such as the checks of what a game asks and the objects' lifetimes, run with both.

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

- **slangc** has to be on the `PATH` to cook shaders for a GPU, or publish a game with one. Assetyard can also be given it with `--slangc`, and publishing with `-p:SlangCompiler=`. Get it from [Slang's releases](https://github.com/shader-slang/slang/releases): Homebrew's `slang` is a different program. Cooking for `GpuApi` `None` doesn't compile shaders, and doesn't need it: its shader files are empty.
- **Only the `.slang` files are in the repository.** What Assetyard cooks is in `Assets/Cooked`, which git ignores. Building a game doesn't cook it: [run Assetyard](09-assets.md#when-it-cooks), or publish the game.
- **A shader that doesn't compile** fails cooking with Slang's message, its file, line and column, and the game keeps the shader it had before.
- **`GpuShader.ReadFromFile`** reads a shader from the [game's assets](09-assets.md#when-it-cooks) into memory from `Memory.Allocator`. `GpuShader.FromBytes` makes one from bytes the game already has, such as a shader in its code. A shader that can't be read is logged as an error, and has no bytes, so making a pipeline with it returns an error. With `GpuApi` `None`, the pipeline is made anyway, and the logged error is how you find out.
- **The pipeline keeps what it needs,** so call the shader's `Destroy` once the pipelines that use it are made.
- **While `assetyard watch` runs,** a game that's built [reloads its shaders](09-assets.md#watching-while-a-game-runs) when they're cooked again.
- **`Dna.slang`,** in `src/cs/production/tools/Assetyard/Shaders`, is included with `#include "Dna.slang"`. Its `DNA_ARGUMENTS` puts the arguments where the graphics API expects them: by value at `buffer(0)` for Metal, and as a pointer in a push constant for Vulkan, so the shader reads them the same way with both. `DNA_GPU_METAL` or `DNA_GPU_VULKAN` is defined, as in C#. It also gives Vulkan one table of all the textures and samplers, so `.Handle` works with both.
- **Matrices** are column-major, as in Metal: write `mul(matrix, vector)`, and put a `Matrix4x4` in the arguments as it is.
- **For Metal,** `Shader` is Metal Shading Language, compiled while the game runs. A shader that doesn't compile returns `ErrorCode.NotParsed` with the compiler's message, and a name that isn't in the shader returns `ErrorCode.NotFound`.
- **For Vulkan,** `Shader` is SPIR-V. Anything else, or SPIR-V that the driver doesn't take, returns `ErrorCode.NotParsed`, and a name that isn't in the shader returns `ErrorCode.NotFound`. A fragment function has to return on every path, also after `discard`.

The shaders will eventually be in C#.

Run an example with `dotnet run --project src/cs/examples/Triangle`, or `Sprite`, `Cubes` or `Particles` instead of `Triangle`. It opens a window.
