// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Sprite;

internal struct SpriteGame : IGame
{
    private const long HeapSize = 4096;
    private const long ArgumentsSize = 256;
    private const long PixelsOffset = 1024;
    private const int FramesInFlight = 2;
    private const int StepsPerSecond = 60;
    private const float SpriteSize = 160;
    private const float PixelsPerSecond = 600;

    public static int Run()
    {
        var heap = GpuDevice.CreateHeap(HeapSize).Value;
        SpritePicture.CopyTo(heap.GetSpan<uint>(PixelsOffset, SpritePicture.Size * SpritePicture.Size));
        var textureOptions = new GpuTextureOptions
        {
            Width = SpritePicture.Size,
            Height = SpritePicture.Size,
            Format = GpuFormat.Rgba8Srgb
        };
        var picture = GpuDevice.CreateTexture(textureOptions).Value;
        var pixelated = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Nearest }).Value;
        var shaderOpened = Files.Open(FileFolder.Game, "Shaders/Sprite.shader"u8);
        if (shaderOpened.IsError)
        {
            Log.Error("The sprite's shader couldn't be read: {0}"u8, shaderOpened.Error);
            return 1;
        }

        var shaderFile = shaderOpened.Value;
        var shaderRead = shaderFile.ReadAll(Memory.Allocator, out var shader);
        shaderFile.Close();
        if (shaderRead.IsError)
        {
            Log.Error("The sprite's shader couldn't be read: {0}"u8, shaderRead.Error);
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
        var clock = new GameClock(StepsPerSecond);
        var controls = default(SpriteControls);
        var position = new Vector2(100, 100);
        var lastPosition = position;
        var isCopied = false;
        var frameCount = 0L;

        while (Game.BeginFrame(out var frame))
        {
            while (Input.PollEvent(out var inputEvent))
            {
                if (inputEvent.Type == InputEventType.KeyDown && inputEvent.Key == Key.Escape)
                {
                    return 0;
                }

                controls.Handle(inputEvent);
            }

            clock.Advance(frame.ElapsedTime);
            while (clock.TryStep())
            {
                lastPosition = position;
                position += controls.Direction * PixelsPerSecond * clock.StepSeconds;
            }

            var commands = frame.Commands;
            if (!isCopied)
            {
                commands.CopyToTexture(heap, PixelsOffset, picture);
                isCopied = true;
            }

            if (frame.TryGetRenderTarget(out var renderTarget))
            {
                var argumentsOffset = frameCount % FramesInFlight * ArgumentsSize;
                heap.Get<Sprite>(argumentsOffset) = new Sprite
                {
                    Position = Vector2.Lerp(lastPosition, position, clock.StepFraction),
                    Size = new Vector2(SpriteSize),
                    ScreenSize = new Vector2(renderTarget.Width, renderTarget.Height),
                    Picture = picture.GpuId,
                    Pixelated = pixelated.GpuId
                };
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = renderTarget,
                    ClearColor = clearColor
                };
                commands.BeginRenderPass(renderPass);
                commands.BindPipeline(pipeline);
                commands.Draw(heap.GpuAddressAt(argumentsOffset), 6);
                commands.EndRenderPass();
            }

            frame.End();
            frameCount++;
        }

        return 0;
    }
}
