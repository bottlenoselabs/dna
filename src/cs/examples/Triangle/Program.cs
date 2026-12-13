// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Triangle;

const int windowWidth = 512;
const int windowHeight = 512;
const long heapSize = 4096;
const long verticesOffset = 256;
const int framesInFlight = 2;

if (Memory.Initialize(new MemoryOptions()).IsError)
{
    return 1;
}

if (Platform.Initialize().IsError)
{
    Memory.Shutdown();
    return 1;
}

var window = Window.Create(new WindowOptions { Title = "DNA triangle"u8, Width = windowWidth, Height = windowHeight }).Value;
if (!window.IsAlive || Gpu.Initialize(new GpuOptions { Window = window, SwapchainFormat = GpuFormat.Bgra8Srgb }).IsError)
{
    window.Destroy();
    Platform.Shutdown();
    Memory.Shutdown();
    return 1;
}

var heap = Gpu.CreateHeap(heapSize).Value;
var vertices = heap.GetSpan<TriangleVertex>(verticesOffset, 3);
vertices[0] = new TriangleVertex { Position = new Vector4(-0.5f, -0.5f, 0, 1), Color = new Vector4(1, 0, 0, 1) };
vertices[1] = new TriangleVertex { Position = new Vector4(0.5f, -0.5f, 0, 1), Color = new Vector4(0, 1, 0, 1) };
vertices[2] = new TriangleVertex { Position = new Vector4(0, 0.5f, 0, 1), Color = new Vector4(0, 0, 1, 1) };
heap.Get<TriangleRoot>(0) = new TriangleRoot { Vertices = heap.GpuAddressAt(verticesOffset) };

var pipeline = Gpu.CreatePipeline(new GpuPipelineOptions
{
    ShaderSource = TriangleShader.Source,
    VertexEntryPoint = "vertexMain"u8,
    FragmentEntryPoint = "fragmentMain"u8,
    ColorFormat = GpuFormat.Bgra8Srgb
}).Value;
var completion = Gpu.CreateTimeline().Value;
Span<GpuCommandPool> commandPools = stackalloc GpuCommandPool[framesInFlight];
for (var i = 0; i < framesInFlight; i++)
{
    commandPools[i] = Gpu.CreateCommandPool().Value;
}

var clearColor = new Vector4(0.1f, 0.1f, 0.12f, 1);
ulong completedFrames = 0;
while (Platform.PumpEvents() && !window.IsCloseRequested)
{
    if (completedFrames >= framesInFlight)
    {
        completion.Wait(completedFrames - framesInFlight + 1);
    }

    var commandPool = commandPools[(int)(completedFrames % framesInFlight)];
    commandPool.Reset();
    var frame = Gpu.Acquire();
    if (!frame.IsAcquired)
    {
        continue;
    }

    var commands = commandPool.Begin();
    commands.BeginRenderPass(new GpuRenderPass { ColorTarget = frame.RenderTarget, ClearColor = clearColor });
    commands.BindPipeline(pipeline);
    commands.Draw(heap.GpuAddressAt(0), 3);
    commands.EndRenderPass();
    commands.End();
    completedFrames++;
    Gpu.SubmitAndPresent(commands, frame, completion, completedFrames);
}

Gpu.WaitIdle();
for (var i = 0; i < commandPools.Length; i++)
{
    commandPools[i].Destroy();
}

completion.Destroy();
pipeline.Destroy();
heap.Destroy();
Gpu.Shutdown();
window.Destroy();
Platform.Shutdown();
Memory.Shutdown();
return 0;
