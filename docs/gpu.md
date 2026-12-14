# DNA Graphics & Compute

DNA Graphics & Compute follows the ideas of [NoGraphicsAPI](https://github.com/sebbbi/NoGraphicsAPI) (MIT), in C#, without its code:

- The game allocates GPU heaps (`Gpu.CreateHeap`) and partitions them itself. A heap has a CPU address to write through and a GPU address that shaders read through.
- Each draw takes one GPU address, of a root struct that the game writes. Shaders read everything else, such as vertices, through the pointers in it. There are no vertex layouts and no descriptor sets.
- Synchronization is a timeline (`GpuTimeline`) that the GPU signals with a value when it's done with a submission, and that the game waits for before it reuses a command pool.

## Initializing

[`Game.Run`](game.md) does this for a game. Without it, initialize the memory first, then the platform, then the GPU, and shut them down in the opposite order. `Platform.Initialize` and `Gpu.Initialize` return `ErrorCode.NotInitialized` without the memory, because it's where they keep track of windows and GPU objects. A game that draws without a window doesn't need the platform.

## GPU objects

Heaps, textures, pipelines, timelines and command pools are [handles](collections.md#pools), and so is a window. A copy is the same object, and `IsAlive` tells whether it's still there:

- After `Destroy()`, no copy is alive. Destroying an object again does nothing. Using it for anything else ends the game, and in Debug builds, the [log](logging.md) says why.
- A swapchain frame's `RenderTarget` is alive until `Gpu.SubmitAndPresent` presents the frame. Ask for it again each frame.
- `Gpu.Shutdown` destroys the objects that are left. Don't keep handles from before it: after the GPU is initialized again, one could lead to a new object.
- `Destroy()` doesn't wait for the GPU. Wait until it's done with an object first, with a timeline or `Gpu.WaitIdle`.
- Any thread can make and destroy objects, such as to load textures while the game draws. Don't destroy one while another thread uses it, use a command pool and its commands on one thread at a time, and acquire and present frames on one thread. Initialize the GPU and shut it down while no other thread uses it.

There can be 1,024 heaps, 16,384 textures, 4,096 pipelines, 256 timelines and 256 command pools at once. Making one more returns `ErrorCode.OutOfRange`.

## Textures

A shader samples a texture through the root struct, like everything else it reads. There's nothing to bind:

```csharp
var textureOptions = new GpuTextureOptions
{
    Width = 256,
    Height = 256,
    Format = GpuFormat.Rgba8Srgb,
    HasMipmaps = true
};
var picture = Gpu.CreateTexture(textureOptions).Value;

commands.CopyToTexture(heap, pixelsOffset, picture);
commands.GenerateMipmaps(picture);

heap.Get<Sprite>(rootOffset) = new Sprite { Picture = picture.GpuId };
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
- **Render textures,** from `Gpu.CreateRenderTexture`, have a `GpuId` too. Draw to one in a render pass, then sample it in a later one. A swapchain frame's `RenderTarget` is only for drawing to.
- **Waiting:** DNA makes the GPU finish copies and mipmaps before later draws sample the texture, and finish drawing to a render texture before later fragment shaders sample it. Vertex shaders don't wait for a render texture.
- Copy and generate mipmaps outside a render pass. A texture can be up to 16,384 pixels wide and high.

`examples/Sprite` draws a picture that moves with WASD or the arrow keys, with [input events](input.md) and a [`GameClock`](time.md).

## Where it runs

It runs on macOS 26 and newer with a Metal 4 GPU (Apple silicon), and calls only the operating system: Objective-C's runtime, AppKit for the window, a `CAMetalLayer`, and Metal 4. Windows and Linux would use Vulkan 1.4 with `VK_EXT_descriptor_heap`. On computers without Metal 4, `Gpu.Initialize` returns `ErrorCode.NotSupported`, and the GPU tests are skipped.

The shaders are Metal Shading Language for now, compiled while the game runs. They will eventually be in C#.

Run an example with `dotnet run --project src/cs/examples/Triangle`, or `Sprite` instead of `Triangle`. It opens a window.
