// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Triangle;

internal struct TriangleGame : IApp
{
    private const long HeapSize = 4096;
    private const long VerticesOffset = 256;

    public static int Run()
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        var vertices = heap.GetSpan<TriangleVertex>(VerticesOffset, 3);
        vertices[0] = new TriangleVertex
        {
            Position = new Vector4(-0.5f, -0.5f, 0, 1),
            Color = Color.FromHex("#ff0000"u8).ToLinear()
        };
        vertices[1] = new TriangleVertex
        {
            Position = new Vector4(0.5f, -0.5f, 0, 1),
            Color = Color.FromHex("#00ff00"u8).ToLinear()
        };
        vertices[2] = new TriangleVertex
        {
            Position = new Vector4(0, 0.5f, 0, 1),
            Color = Color.FromHex("#0000ff"u8).ToLinear()
        };
        heap.Get<Triangle>(0) = new Triangle { Vertices = heap.GetGpuSpan<TriangleVertex>(VerticesOffset, 3) };

        var shader = GpuShader.ReadFromFile("shaders/triangle.shader"u8);

        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var clearColor = Color.FromHex("#595961"u8);

        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    return 0;
                }
            }

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                var commands = frame.Commands;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = clearColor
                };
                commands.BeginRenderPass(renderPass);
                commands.BindPipeline(pipeline);
                commands.Draw(heap.GpuAddressAt(0), 3);
                commands.EndRenderPass();
            }

            frame.End();
        }

        return 0;
    }
}
