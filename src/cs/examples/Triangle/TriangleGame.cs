// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Triangle;

internal struct TriangleGame : IGame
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
            Color = new Vector4(1, 0, 0, 1)
        };
        vertices[1] = new TriangleVertex
        {
            Position = new Vector4(0.5f, -0.5f, 0, 1),
            Color = new Vector4(0, 1, 0, 1)
        };
        vertices[2] = new TriangleVertex
        {
            Position = new Vector4(0, 0.5f, 0, 1),
            Color = new Vector4(0, 0, 1, 1)
        };
        heap.Get<Triangle>(0) = new Triangle { Vertices = heap.GpuAddressAt(VerticesOffset) };

        var shaderOpened = Files.Open(FileFolder.Game, "Shaders/Triangle.shader"u8);
        if (shaderOpened.IsError)
        {
            Log.Error("The triangle's shader couldn't be read: {0}"u8, shaderOpened.Error);
            return 1;
        }

        var shaderFile = shaderOpened.Value;
        var shaderRead = shaderFile.ReadAll(Memory.Allocator, out var shader);
        shaderFile.Close();
        if (shaderRead.IsError)
        {
            Log.Error("The triangle's shader couldn't be read: {0}"u8, shaderRead.Error);
            return 1;
        }

        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader.Bytes,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        Memory.Allocator.Free(shader);
        var clearColor = new Vector4(0.1f, 0.1f, 0.12f, 1);

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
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
