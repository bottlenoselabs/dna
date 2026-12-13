# DNA Graphics & Compute

DNA Graphics & Compute follows the ideas of [NoGraphicsAPI](https://github.com/sebbbi/NoGraphicsAPI) (MIT), in C#, without its code:

- The game allocates GPU heaps (`Gpu.CreateHeap`) and partitions them itself. A heap has a CPU address to write through and a GPU address that shaders read through.
- Each draw takes one GPU address, of a root struct that the game writes. Shaders read everything else, such as vertices, through the pointers in it. There are no vertex layouts and no descriptor sets.
- Synchronization is a timeline (`GpuTimeline`) that the GPU signals with a value when it's done with a submission, and that the game waits for before it reuses a command pool.

It runs on macOS 26 and newer with a Metal 4 GPU (Apple silicon), and calls only the operating system: Objective-C's runtime, AppKit for the window, a `CAMetalLayer`, and Metal 4. Windows and Linux would use Vulkan 1.4 with `VK_EXT_descriptor_heap`. On computers without Metal 4, `Gpu.Initialize` returns `ErrorCode.NotSupported`, and the GPU tests are skipped.

The shaders are Metal Shading Language for now, compiled while the game runs. They will eventually be in C#.

Run the triangle with `dotnet run --project src/cs/examples/Triangle`. It opens a window.
