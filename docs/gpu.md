# DNA Graphics & Compute

DNA Graphics & Compute follows the ideas of [NoGraphicsAPI](https://github.com/sebbbi/NoGraphicsAPI) (MIT), in C#, without its code:

- The game allocates GPU heaps (`GpuDevice.CreateHeap`) and partitions them itself. A heap has a CPU address to write through and a GPU address that shaders read through.
- Each draw and each compute takes one GPU address, of a struct that the game writes: the shader's arguments. Shaders read everything else, such as vertices, through the pointers in it. There are no vertex layouts and no descriptor sets.
- Synchronization is a timeline (`GpuTimeline`) that the GPU signals with a value when it's done with a submission, and that the game waits for before it reuses a command pool.

## Initializing

[`Game.Run`](game.md) does this for a game. Without it, initialize the memory first, then the input, then the platform, then the GPU, and shut them down in the opposite order. `Input.Initialize`, `Platform.Initialize` and `GpuDevice.Initialize` return `ErrorCode.NotInitialized` without the memory, because it's where they keep track of events, windows and GPU objects. `Platform.Initialize` also needs the input, because it's where the window's events go. A game that draws without a window doesn't need the platform.

## GPU objects

Heaps, textures, pipelines, timelines and command pools are [ids](collections.md#object-pools), and so is a window. A copy is the same object, and `IsAlive` tells whether it's still there:

- After `Destroy()`, no copy is alive. Destroying an object again does nothing. Using it for anything else ends the game, and the [log](logging.md) says why.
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

The shader declares the same struct, where a GPU address is a pointer:

```metal
struct Cube
{
    float4x4 modelToScreen;
    device const CubeVertex* vertices;
};

vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant Cube& cube [[buffer(0)]])
```

- Name the struct after what it describes, such as `Cube` or `Sprite`.
- Both structs need the same fields in the same order. Nothing checks this, and a difference gives wrong pictures instead of an error. Watch out for `Vector3`: it takes 12 bytes in C#, and a `float3` takes 16 in a shader.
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

heap.Get<Sprite>(argumentsOffset) = new Sprite { Picture = picture.GpuId };
```

`GpuId` is a `ulong` in C#, and a `texture2d<float>` in the shader's struct. The sampler is part of the shader:

```metal
struct Sprite
{
    texture2d<float> picture;
};

constexpr sampler pixelated(filter::nearest);
float4 color = sprite.picture.sample(pixelated, textureCoordinate);
```

- **Pixels** come from a heap: 4 bytes each, row after row from the top, with nothing between the rows. Until the GPU is done with the copy, don't change them or destroy the heap. What's in a texture before its first copy is undefined.
- **Formats:** use `Rgba8Srgb` for pictures, and `Rgba8Unorm` for numbers that aren't colors, such as a mask.
- **Mipmaps** are smaller versions of a picture, which keep it from flickering when it's drawn small. `GenerateMipmaps` makes them from the full size, so call it after each copy.
- **Render textures,** from `GpuDevice.CreateRenderTexture`, have a `GpuId` too. Draw to one in a render pass, then sample it in a later one. A swapchain frame's `RenderTarget` is only for drawing to.
- **Waiting:** DNA makes the GPU finish copies and mipmaps before later draws sample the texture, and finish drawing to a render texture before later fragment shaders sample it. Vertex shaders don't wait for a render texture.
- Copy and generate mipmaps outside a render pass. A texture can be up to 16,384 pixels wide and high.

`examples/Sprite` draws a picture that moves with WASD or the arrow keys, with [input events](input.md) and a [`GameClock`](time.md).

## Depth

With a depth texture, what's near hides what's behind it, in whatever order it's drawn:

```csharp
var depth = GpuDevice.CreateRenderTexture(width, height, GpuFormat.Depth32Float).Value;

var pipelineOptions = new GpuRenderPipelineOptions
{
    ShaderSource = CubeShader.Source,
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
- **For near at 0 and far at 1,** set `ClearDepth` to 1 and use `GpuCompare.Less`. If you forget `ClearDepth`, nothing is drawn, and the [log](logging.md) says why.
- **The size** has to be the same as the `ColorTarget`'s, so make a new depth texture when the window's size changes. Call `GpuDevice.WaitIdle` before you destroy the old one.
- **Each render pass** clears the depth, and doesn't keep it afterwards. Shaders can't sample a depth texture yet. One depth texture is enough for all frames, because DNA makes the GPU finish one render pass's depth before the next one starts.
- **A pipeline** without `DepthCompare` and `IsDepthWritten` draws over everything, such as for a menu. For things you can see through, set `DepthCompare` but not `IsDepthWritten`.

## Indexed draws

The triangles of a model share corners. With indexes, each corner is in memory once, and 3 indexes make a triangle:

```csharp
commands.DrawIndexed(heap.GpuAddressAt(argumentsOffset), heap.GpuAddressAt(indicesOffset), indexCount, GpuIndexFormat.UInt16);
```

The indexes are in a heap, like everything else. The shader gets each index as its `vertex_id`, and reads the vertex through its arguments. Use `UInt16` for models with up to 65,535 vertices, since it takes half the memory, and `UInt32` for larger ones. Indexes have to start at a multiple of their size.

## Compute

A compute shader runs many times at once on the GPU, and writes its results through its arguments. The game chooses how many times:

```csharp
var pipelineOptions = new GpuComputePipelineOptions
{
    ShaderSource = ParticleShader.Source,
    EntryPoint = "moveParticle"u8,
    GroupWidth = 64
};
var moveParticles = GpuDevice.CreateComputePipeline(pipelineOptions).Value;

commands.Compute(moveParticles, heap.GpuAddressAt(argumentsOffset), particleCount);
```

Each run gets its own index, from 0:

```metal
struct ParticleCloud
{
    device Particle* particles;
    uint particleCount;
    float stepSeconds;
};

kernel void moveParticle(uint index [[thread_position_in_grid]], constant ParticleCloud& cloud [[buffer(0)]])
{
    if (index < cloud.particleCount)
    {
        cloud.particles[index].position += cloud.particles[index].velocity * cloud.stepSeconds;
    }
}
```

- **Groups:** the GPU runs a shader in groups, and `GroupWidth` is how many runs are in one. Use 64 if you don't know what to choose. A pipeline without a `GroupWidth` is an error, and so are groups of more than 1,024.
- **The count is rounded up** to whole groups, so the shader can run more often than you asked for. Put the count in the arguments and check the index, as above. Without the check, the shader writes past the end.
- **Pictures:** for a shader that runs once for each pixel, call `Compute` with a width and a height, and set `GroupHeight` too. Groups of 8 by 8 work well. The index is a `uint2` then.
- **Waiting:** DNA makes each `Compute` wait for the GPU's earlier work, and later work wait for it. It can read what the one before wrote, and a draw can read what it wrote.
- **On the CPU,** read the results from the heap after the timeline says that the GPU is done.
- Call `Compute` outside a render pass.

A compute shader can also write a texture that was created with `IsWrittenByShaders`. Its format has to be `Rgba8Unorm`. The arguments take its `GpuId`, as for a texture that's read, and the shader declares it as `texture2d<float, access::write>`:

```metal
picture.write(color, position);
```

`examples/Particles` moves and draws 100,000 particles that follow the mouse.

## Where it runs

It runs on macOS 27 and newer with a Metal 4 GPU (Apple silicon), and calls only the operating system: Objective-C's runtime, AppKit for the window, a `CAMetalLayer`, and Metal 4. Windows and Linux would use Vulkan 1.4 with `VK_EXT_descriptor_heap`. On older versions of macOS and computers without Metal 4, `GpuDevice.Initialize` returns `ErrorCode.NotSupported`, and the GPU tests are skipped.

The graphics API is chosen when the game is built, not while it runs, so a game has no code for the APIs it doesn't use, and pays nothing to choose between them. `GpuApi` in the project file, or `-p:GpuApi=` on the command line, names it, and `GpuDevice.Api` says which one a game was built with:

- `Metal`, the default on macOS.
- `None`, the default on Windows and Linux until there's Vulkan: a game without a GPU, for tests, CI and AI tools. Everything works and is checked as with a GPU, but nothing is drawn or computed. Heaps are memory from the engine's budget, so their `Get` and `GetSpan` work, and `GpuAddress` is a number that's never used. Shaders aren't compiled, timelines reach each value when it's submitted, and `ReadPixels` gives zeros. With a window, the window stays empty, and frames don't wait for its display.

A game is built for the computer that builds it, so Windows and Linux will get Vulkan by default once it's there. Each API has a folder in `Gpu/`, such as `Gpu/Apple/` for Metal and `Gpu/None/`, with a static class `GpuBackend` that has the same functions in each, and only that folder's files are built: a game has no code for the APIs it doesn't use, and a game built with `None` doesn't link Metal. `GpuDevice`, `GpuCommands` and the other types keep the objects, check what the game asks, and call `GpuBackend`. For code that has to differ, `DNA_GPU_METAL` or `DNA_GPU_NONE` is defined.

The tests that look at what the GPU drew or computed are skipped with `None`; the others, such as the checks of what a game asks and the objects' lifetimes, run with both.

The shaders are Metal Shading Language for now, version 4.0, compiled while the game runs. A shader that doesn't compile returns `ErrorCode.NotParsed` with the compiler's message, and a name that isn't in the shader returns `ErrorCode.NotFound`. The shaders will eventually be in C#.

Run an example with `dotnet run --project src/cs/examples/Triangle`, or `Sprite`, `Cubes` or `Particles` instead of `Triangle`. It opens a window.
