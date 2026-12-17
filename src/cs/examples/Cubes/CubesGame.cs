// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Cubes;

internal struct CubesGame : IGame
{
    private const long HeapSize = 4096;
    private const long CubeSize = 256;
    private const long VerticesOffset = 1024;
    private const long IndicesOffset = 2048;
    private const int CubeCount = 2;
    private const int FramesInFlight = 2;
    private const float RadiansPerSecond = 1;
    private const float OrbitDistance = 3.5f;
    private const float SmallCubeScale = 0.5f;

    public static int Run()
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        CubeModel.CopyTo(heap.GetSpan<CubeVertex>(VerticesOffset, CubeModel.VertexCount), heap.GetSpan<ushort>(IndicesOffset, CubeModel.IndexCount));
        var shaderOpened = Files.Open(FileFolder.Game, "Shaders/Cube.shader"u8);
        if (shaderOpened.IsError)
        {
            Log.Error("The cube's shader couldn't be read: {0}"u8, shaderOpened.Error);
            return 1;
        }

        var shaderFile = shaderOpened.Value;
        var shaderRead = shaderFile.ReadAll(Memory.Allocator, out var shader);
        shaderFile.Close();
        if (shaderRead.IsError)
        {
            Log.Error("The cube's shader couldn't be read: {0}"u8, shaderRead.Error);
            return 1;
        }

        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader.Bytes,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        Memory.Allocator.Free(shader);

        var clearColor = new Vector4(0.1f, 0.1f, 0.12f, 1);
        var time = TimeSpan.Zero;
        var depthTexture = default(DepthTexture);
        var frameCount = 0L;

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    return 0;
                }
            }

            time += frame.ElapsedTime;
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                var angle = (float)time.TotalSeconds * RadiansPerSecond;
                var worldToScreen = CubesCamera.GetWorldToScreen(renderTarget.Width, renderTarget.Height);
                var largeCube = Matrix4x4.CreateRotationY(angle / 2);
                var smallCube = Matrix4x4.CreateScale(SmallCubeScale) * Matrix4x4.CreateRotationX(angle) * Matrix4x4.CreateTranslation(OrbitDistance, 0, 0) * Matrix4x4.CreateRotationY(angle);
                var firstCubeOffset = frameCount % FramesInFlight * CubeCount * CubeSize;
                var cubes = heap.GpuAddressAt(firstCubeOffset);
                WriteCube(heap, firstCubeOffset, largeCube, worldToScreen);
                WriteCube(heap, firstCubeOffset + CubeSize, smallCube, worldToScreen);

                var commands = frame.Commands;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = clearColor,
                    DepthTarget = depthTexture.GetWithSizeOf(renderTarget)
                };
                commands.BeginRenderPass(renderPass);
                commands.BindPipeline(pipeline);
                for (var i = 0; i < CubeCount; i++)
                {
                    commands.DrawIndexed(cubes + (ulong)(i * CubeSize), heap.GpuAddressAt(IndicesOffset), CubeModel.IndexCount, GpuIndexFormat.UInt16);
                }

                commands.EndRenderPass();
            }

            frame.End();
            frameCount++;
        }

        return 0;
    }

    private static void WriteCube(
        GpuHeap heap,
        long offset,
        in Matrix4x4 modelToWorld,
        in Matrix4x4 worldToScreen)
    {
        heap.Get<Cube>(offset) = new Cube
        {
            ModelToScreen = modelToWorld * worldToScreen,
            Vertices = heap.GpuAddressAt(VerticesOffset)
        };
    }
}
