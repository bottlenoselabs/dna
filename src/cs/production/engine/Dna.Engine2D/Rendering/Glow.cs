// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Glow
{
    private const int FramesInFlight = 2;
    private const int DrawsPerFrame = 4;
    private const int VertexCount = 3;
    private const int BlurredRowCount = 180;
    private const long ArgumentsSize = 256;

    private GpuHeap _heap;
    private GpuSampler _sampler;
    private GpuRenderPipeline _brightPipeline;
    private GpuRenderPipeline _blurPipeline;
    private GpuRenderPipeline _addPipeline;
    private GpuTexture _worldTarget;
    private GpuTexture _blurredAcross;
    private GpuTexture _blurred;
    private GpuFormat _colorFormat;
    private long _drawCount;

    public readonly bool IsAlive => _heap.IsAlive;

    private readonly long FrameOffset => _drawCount % FramesInFlight * DrawsPerFrame * ArgumentsSize;

    public static Result<Glow> Create(GpuFormat colorFormat)
    {
        var sampler = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
        if (sampler.IsError)
        {
            return sampler.Error;
        }

        var heap = GpuDevice.CreateHeap(FramesInFlight * DrawsPerFrame * ArgumentsSize);
        if (heap.IsError)
        {
            sampler.Value.Destroy();
            return heap.Error;
        }

        var shader = GpuShader.ReadFromFile("Dna/Engine2D/Rendering/Glow.shader"u8);
        var brightPipeline = CreatePipeline(shader, "brightFragmentMain"u8, colorFormat);
        var blurPipeline = CreatePipeline(shader, "blurFragmentMain"u8, colorFormat);
        var addPipeline = CreatePipeline(shader, "addFragmentMain"u8, colorFormat);
        shader.Destroy();
        if (brightPipeline.IsError || blurPipeline.IsError || addPipeline.IsError)
        {
            DestroyMade(addPipeline);
            DestroyMade(blurPipeline);
            DestroyMade(brightPipeline);
            heap.Value.Destroy();
            sampler.Value.Destroy();
            return brightPipeline.IsError ? brightPipeline.Error : blurPipeline.IsError ? blurPipeline.Error : addPipeline.Error;
        }

        return new Glow
        {
            _heap = heap.Value,
            _sampler = sampler.Value,
            _brightPipeline = brightPipeline.Value,
            _blurPipeline = blurPipeline.Value,
            _addPipeline = addPipeline.Value,
            _colorFormat = colorFormat
        };
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        DestroyTargets();
        _addPipeline.Destroy();
        _blurPipeline.Destroy();
        _brightPipeline.Destroy();
        _sampler.Destroy();
        _heap.Destroy();
        this = default;
    }

    public GpuTexture GetWorldTarget(GpuViewport area)
    {
        var width = Math.Max(1, (int)MathF.Round(area.Size.X));
        var height = Math.Max(1, (int)MathF.Round(area.Size.Y));
        if (_worldTarget.IsAlive && _worldTarget.Width == width && _worldTarget.Height == height)
        {
            return _worldTarget;
        }

        GpuDevice.WaitIdle();
        DestroyTargets();
        var pixelsPerBlurredPixel = Math.Max(1, (int)MathF.Round((float)height / BlurredRowCount));
        var blurredWidth = Math.Max(1, width / pixelsPerBlurredPixel);
        var blurredHeight = Math.Max(1, height / pixelsPerBlurredPixel);
        _worldTarget = GpuDevice.CreateRenderTexture(width, height, _colorFormat).Value;
        _blurredAcross = GpuDevice.CreateRenderTexture(blurredWidth, blurredHeight, _colorFormat).Value;
        _blurred = GpuDevice.CreateRenderTexture(blurredWidth, blurredHeight, _colorFormat).Value;
        return _worldTarget;
    }

    public void Blur(GpuCommands commands, float leastBrightness)
    {
        if (leastBrightness is not (>= 0 and < 1))
        {
            Checks.Fail("A Glow's leastBrightness is from 0 to below 1, and it's {0}."u8, leastBrightness);
            return;
        }

        if (!CheckWorldTarget())
        {
            return;
        }

        _drawCount++;
        var blurredPixel = Vector2.One / new Vector2(_blurred.Width, _blurred.Height);
        var bright = new GlowArguments
        {
            Picture = _worldTarget.GpuId,
            Sampler = _sampler.GpuId,
            Step = blurredPixel,
            LeastBrightness = leastBrightness
        };
        DrawTo(
            commands,
            _blurred,
            _brightPipeline,
            0,
            bright);
        var across = new GlowArguments
        {
            Picture = _blurred.GpuId,
            Sampler = _sampler.GpuId,
            Step = new Vector2(blurredPixel.X, 0)
        };
        DrawTo(
            commands,
            _blurredAcross,
            _blurPipeline,
            1,
            across);
        var down = new GlowArguments
        {
            Picture = _blurredAcross.GpuId,
            Sampler = _sampler.GpuId,
            Step = new Vector2(0, blurredPixel.Y)
        };
        DrawTo(
            commands,
            _blurred,
            _blurPipeline,
            2,
            down);
    }

    public readonly void Draw(GpuCommands commands, float strength)
    {
        if (!CheckWorldTarget())
        {
            return;
        }

        var added = new GlowArguments
        {
            Picture = _worldTarget.GpuId,
            BlurredPicture = _blurred.GpuId,
            Sampler = _sampler.GpuId,
            Strength = strength
        };
        DrawPicture(
            commands,
            _addPipeline,
            3,
            added);
    }

    private static Result<GpuRenderPipeline> CreatePipeline(
        GpuShader shader,
        ReadOnlySpan<byte> fragmentEntryPoint,
        GpuFormat colorFormat)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = fragmentEntryPoint,
            ColorFormat = colorFormat
        };
        return GpuDevice.CreateRenderPipeline(options);
    }

    private static void DestroyMade(in Result<GpuRenderPipeline> pipeline)
    {
        if (!pipeline.IsError)
        {
            pipeline.Value.Destroy();
        }
    }

    private readonly bool CheckWorldTarget()
    {
        if (_worldTarget.IsAlive)
        {
            return true;
        }

        Checks.Fail("A Glow has nothing to draw: draw the world to its GetWorldTarget first."u8);
        return false;
    }

    private readonly void DrawTo(
        GpuCommands commands,
        GpuTexture target,
        GpuRenderPipeline pipeline,
        int draw,
        in GlowArguments arguments)
    {
        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = target });
        DrawPicture(
            commands,
            pipeline,
            draw,
            arguments);
        commands.EndRenderPass();
    }

    private readonly void DrawPicture(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        int draw,
        in GlowArguments arguments)
    {
        var argumentsOffset = FrameOffset + (draw * ArgumentsSize);
        _heap.Get<GlowArguments>(argumentsOffset) = arguments;
        commands.BindPipeline(pipeline);
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), VertexCount);
    }

    private readonly void DestroyTargets()
    {
        _blurred.Destroy();
        _blurredAcross.Destroy();
        _worldTarget.Destroy();
    }
}
