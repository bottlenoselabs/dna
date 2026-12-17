// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Particles;

internal struct ParticlesGame : IGame
{
    private const int ParticleCount = 100_000;
    private const int VerticesPerParticle = 6;
    private const float ParticleSize = 2;
    private const float CloudRadius = 0.35f;
    private const int GroupSize = 64;
    private const long HeapSize = 4 * 1024 * 1024;
    private const long ArgumentsSize = 256;
    private const long ParticlesOffset = 1024;
    private const int FramesInFlight = 2;
    private const int StepsPerSecond = 60;

    public static int Run()
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        var shaderOpened = Files.Open(FileFolder.Game, "Shaders/Particle.shader"u8);
        if (shaderOpened.IsError)
        {
            Log.Error("The particles' shader couldn't be read: {0}"u8, shaderOpened.Error);
            return 1;
        }

        var shaderFile = shaderOpened.Value;
        var shaderRead = shaderFile.ReadAll(Memory.Allocator, out var shader);
        shaderFile.Close();
        if (shaderRead.IsError)
        {
            Log.Error("The particles' shader couldn't be read: {0}"u8, shaderRead.Error);
            return 1;
        }

        var movePipelineOptions = new GpuComputePipelineOptions
        {
            Shader = shader.Bytes,
            EntryPoint = "moveParticle"u8,
            GroupWidth = GroupSize
        };
        var movePipeline = GpuDevice.CreateComputePipeline(movePipelineOptions).Value;
        var drawPipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader.Bytes,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb
        };
        var drawPipeline = GpuDevice.CreateRenderPipeline(drawPipelineOptions).Value;
        Memory.Allocator.Free(shader);

        var clearColor = new Vector4(0.005f, 0.005f, 0.01f, 1);
        var clock = new GameClock(StepsPerSecond);
        var center = Vector2.Zero;
        var screenSize = Vector2.One;
        var isPlaced = false;
        var frameCount = 0L;

        while (Game.BeginFrame(out var frame))
        {
            var isVisible = frame.TryGetRenderTarget(out var renderTarget);
            if (isVisible)
            {
                screenSize = new Vector2(renderTarget.Width, renderTarget.Height);
            }

            if (isVisible && !isPlaced)
            {
                center = screenSize / 2;
                ParticleCloud.Fill(heap.GetSpan<Particle>(ParticlesOffset, ParticleCount), center, screenSize.Y * CloudRadius);
                isPlaced = true;
            }

            while (Input.PollEvent(out var inputEvent))
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    return 0;
                }

                if (inputEvent.Type == InputEventType.MouseMove)
                {
                    center = inputEvent.MousePosition;
                }
            }

            clock.Advance(frame.ElapsedTime);
            var argumentsOffset = frameCount % FramesInFlight * ArgumentsSize;
            var arguments = heap.GpuAddressAt(argumentsOffset);
            var commands = frame.Commands;
            while (clock.TryStep())
            {
                commands.Compute(movePipeline, arguments, ParticleCount);
            }

            heap.Get<ParticleCloud>(argumentsOffset) = new ParticleCloud
            {
                Particles = heap.GpuAddressAt(ParticlesOffset),
                ParticleCount = ParticleCount,
                ParticleSize = ParticleSize,
                Center = center,
                ScreenSize = screenSize,
                Angle = (float)(clock.Time.TotalSeconds % Math.Tau),
                StepSeconds = clock.StepSeconds,
                StepFraction = clock.StepFraction
            };

            if (isVisible)
            {
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = clearColor
                };
                commands.BeginRenderPass(renderPass);
                commands.BindPipeline(drawPipeline);
                commands.Draw(arguments, ParticleCount * VerticesPerParticle);
                commands.EndRenderPass();
            }

            frame.End();
            frameCount++;
        }

        return 0;
    }
}
