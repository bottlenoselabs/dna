// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Examples.Triangle;

const long heapSize = 4096;
const long verticesOffset = 256;

var started = Game.Start(new GameOptions { Title = "DNA triangle"u8, Width = 512, Height = 512 });
if (started.IsError)
{
    Log.Error("The triangle couldn't start: {0}"u8, started.Error);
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
var clearColor = new Vector4(0.1f, 0.1f, 0.12f, 1);

while (Game.BeginFrame(out var frame))
{
    if (frame.TryGetRenderTarget(out var renderTarget))
    {
        var commands = frame.Commands;
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = renderTarget, ClearColor = clearColor });
        commands.BindPipeline(pipeline);
        commands.Draw(heap.GpuAddressAt(0), 3);
        commands.EndRenderPass();
    }

    frame.End();
}

Game.Stop();
return 0;
