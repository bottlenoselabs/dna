// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct AppReplayView
{
    private const int VertexCount = 3;
    private const long ArgumentsSize = 256;

    private static readonly Vector4 BarColor = new(0, 0, 0, 1);

    private GpuHeap _heap;
    private GpuSampler _sampler;
    private GpuRenderPipeline _pipeline;

    public readonly bool IsAlive => _heap.IsAlive;

    public static Result Create(GpuFormat colorFormat, out AppReplayView view)
    {
        view = default;
        var sampler = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
        if (sampler.IsError)
        {
            return sampler.Error;
        }

        view._sampler = sampler.Value;
        var shader = GpuShader.ReadFromFile("Dna/App/AppReplayView.shader"u8);
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = colorFormat
        };
        var pipeline = GpuDevice.CreateRenderPipeline(pipelineOptions);
        shader.Destroy();
        if (pipeline.IsError)
        {
            view.Destroy();
            return pipeline.Error;
        }

        view._pipeline = pipeline.Value;
        var heap = GpuDevice.CreateHeap(GpuDevice.FramesInFlight * ArgumentsSize);
        if (heap.IsError)
        {
            view.Destroy();
            return heap.Error;
        }

        view._heap = heap.Value;
        return Result.Success;
    }

    public static GpuViewport Fit(Vector2 imageSize, Vector2 windowSize)
    {
        var windowPerImage = windowSize / imageSize;
        var size = imageSize * Math.Min(windowPerImage.X, windowPerImage.Y);
        var bars = (windowSize - size) / 2;
        return new GpuViewport
        {
            Position = new Vector2(MathF.Floor(bars.X), MathF.Floor(bars.Y)),
            Size = size
        };
    }

    public readonly void Draw(
        GpuCommands commands,
        GpuTexture image,
        GpuTexture window,
        int frameIndex)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = window,
            ClearColor = BarColor
        };
        commands.BeginRenderPass(renderPass);
        if (image.IsAlive)
        {
            var offset = frameIndex * ArgumentsSize;
            _heap.GetSpan<AppReplayViewArguments>(offset, 1)[0] = new AppReplayViewArguments
            {
                Image = image.GpuId,
                Sampler = _sampler.GpuId
            };
            var imageSize = new Vector2(image.Width, image.Height);
            var windowSize = new Vector2(window.Width, window.Height);
            commands.SetViewport(Fit(imageSize, windowSize));
            commands.BindPipeline(_pipeline);
            commands.Draw(_heap.GpuAddressAt(offset), VertexCount);
        }

        commands.EndRenderPass();
    }

    public void Destroy()
    {
        _heap.Destroy();
        _pipeline.Destroy();
        _sampler.Destroy();
        this = default;
    }
}
