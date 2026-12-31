// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Examples.Swarm;

internal struct SwarmGame : IApp
{
    public const float CameraDistance = 4;

    private const int BeeCount = 30_000;
    private const float RadiansPerSecond = 0.7f;
    private const float HiveDistance = 0.8f;
    private const float LongestFrame = 1f / 30;
    private const int StepsPerFrame = 16;

    public static int Run()
    {
        var shader = GpuShader.ReadFromFile("shaders/swarm.shader"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            Blend = GpuBlend.Alpha
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions).Value;
        shader.Destroy();
        var world = CreateWorld();
        var bees = world.Query<Bee>();
        world.AddSystem(default(Flying), bees, SystemPhase.OnUpdate);
        FlyUntilClosed(world, bees, pipeline);
        GpuDevice.WaitIdle();
        world.Destroy();
        pipeline.Destroy();
        return 0;
    }

    private static World CreateWorld()
    {
        var world = World.Create("Swarm"u8);
        var random = RandomGenerator.Create(1);
        for (var i = 0; i < BeeCount; i++)
        {
            var bee = new Bee
            {
                Position = GetRandom(ref random),
                Velocity = GetRandom(ref random)
            };
            _ = world.CreateEntity().Set(bee);
        }

        return world;
    }

    private static Vector3 GetRandom(ref RandomGenerator random)
    {
        var x = random.GetBetween(-1, 1);
        var y = random.GetBetween(-1, 1);
        var z = random.GetBetween(-1, 1);
        return new Vector3(x, y, z);
    }

    private static void FlyUntilClosed(
        World world,
        EntityQuery bees,
        GpuRenderPipeline pipeline)
    {
        var isInOrder = false;
        var angle = 0f;
        var frameCount = 0;
        var startTicks = Stopwatch.GetTimestamp();
        while (App.BeginFrame(out var frame))
        {
            foreach (ref readonly var inputEvent in frame.InputEvents)
            {
                if (inputEvent.Type != InputEventType.KeyDown)
                {
                    continue;
                }

                if (inputEvent.Key == Key.Escape)
                {
                    return;
                }

                if (inputEvent.Key == Key.Space)
                {
                    LogFrameTime(isInOrder, frameCount, startTicks);
                    isInOrder = !isInOrder;
                    frameCount = 0;
                    startTicks = Stopwatch.GetTimestamp();
                }
            }

            var seconds = Math.Min((float)frame.ElapsedTime.TotalSeconds, LongestFrame);
            angle = (angle + (seconds * RadiansPerSecond)) % MathF.Tau;
            var (sin, cos) = Maths.SinCos(angle);
            var hive = new Vector3(cos, sin * cos, sin) * HiveDistance;
            var hives = new Hives
            {
                First = hive,
                Second = -hive,
                Seconds = seconds / StepsPerFrame
            };
            world.Set(hives);
            for (var step = 0; step < StepsPerFrame; step++)
            {
                world.Progress();
            }

            frame.AddToStateHash(world);
            var drawing = new DrawingBees
            {
                Bees = Copy(bees, frame.MemoryCpu),
                Pipeline = pipeline
            };
            frameCount++;
            if (!isInOrder)
            {
                frame.Draw(drawing);
                continue;
            }

            frame.EndUpdate();
            frame.BeginDraw();
            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                drawing.Draw(frame.Commands, renderTarget);
            }

            frame.End();
        }
    }

    private static ArrayFrozen<Bee> Copy(EntityQuery bees, MemoryAllocatorLinearCpu memory)
    {
        var copy = memory.CreateArrayFrozen<Bee>(bees.Count);
        var copiedCount = 0;
        foreach (var table in bees)
        {
            var rows = table.GetSpan<Bee>();
            rows.CopyTo(copy.AsSpan()[copiedCount..]);
            copiedCount += rows.Length;
        }

        return copy;
    }

    private static void LogFrameTime(
        bool isInOrder,
        int frameCount,
        long startTicks)
    {
        var milliseconds = Stopwatch.GetElapsedTime(startTicks).TotalMilliseconds / Math.Max(frameCount, 1);
        var way = isInOrder ? "after its update"u8 : "beside the next update"u8;
        Log.Info("Each frame was drawn {0}, and took {1} ms on average"u8, way, Math.Round(milliseconds, 2));
    }
}
