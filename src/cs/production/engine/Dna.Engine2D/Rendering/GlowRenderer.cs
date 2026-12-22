// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct GlowRenderer
{
    public const float MaximumStrength = 4;

    private const int FramesInFlight = 2;
    private const int DrawsPerFrame = 4;
    private const int VertexCount = 3;
    private const int BlurredRowCount = 180;
    private const long ArgumentsSize = 256;

    private GpuHeap _heap;
    private GpuSampler _sampler;
    private GpuRenderPipeline _spritePipeline;
    private GpuRenderPipeline _shrinkPipeline;
    private GpuRenderPipeline _blurPipeline;
    private GpuRenderPipeline _addPipeline;
    private GpuTexture _worldTarget;
    private GpuTexture _glowing;
    private GpuTexture _blurredAcross;
    private GpuTexture _blurred;
    private GpuFormat _colorFormat;
    private long _drawCount;
    private bool _isAnythingGlowing;

    public static bool IsSupported => GpuDevice.Api != GpuApi.WebGpu;

    public readonly bool IsAlive => _heap.IsAlive;

    private readonly long FrameOffset => _drawCount % FramesInFlight * DrawsPerFrame * ArgumentsSize;

    public static Result<GlowRenderer> Create(GpuFormat colorFormat)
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

        var spriteShader = GpuShader.ReadFromFile("Dna/Engine2D/Rendering/Sprites.shader"u8);
        var spritePipeline = CreatePipeline(
            spriteShader,
            "glowFragmentMain"u8,
            colorFormat,
            GpuBlend.Alpha);
        spriteShader.Destroy();
        var shader = GpuShader.ReadFromFile("Dna/Engine2D/Rendering/Glow.shader"u8);
        var shrinkPipeline = CreatePipeline(
            shader,
            "shrinkFragmentMain"u8,
            colorFormat,
            GpuBlend.None);
        var blurPipeline = CreatePipeline(
            shader,
            "blurFragmentMain"u8,
            colorFormat,
            GpuBlend.None);
        var addPipeline = CreatePipeline(
            shader,
            "addFragmentMain"u8,
            colorFormat,
            GpuBlend.None);
        shader.Destroy();
        if (spritePipeline.IsError || shrinkPipeline.IsError || blurPipeline.IsError || addPipeline.IsError)
        {
            DestroyMade(addPipeline);
            DestroyMade(blurPipeline);
            DestroyMade(shrinkPipeline);
            DestroyMade(spritePipeline);
            heap.Value.Destroy();
            sampler.Value.Destroy();
            return spritePipeline.IsError ? spritePipeline.Error
                : shrinkPipeline.IsError ? shrinkPipeline.Error
                : blurPipeline.IsError ? blurPipeline.Error
                : addPipeline.Error;
        }

        return new GlowRenderer
        {
            _heap = heap.Value,
            _sampler = sampler.Value,
            _spritePipeline = spritePipeline.Value,
            _shrinkPipeline = shrinkPipeline.Value,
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
        _shrinkPipeline.Destroy();
        _spritePipeline.Destroy();
        _sampler.Destroy();
        _heap.Destroy();
        this = default;
    }

    public GpuRenderPass GetWorldPass(
        ref Renderer renderer,
        GpuViewport area,
        Vector4 clearColor)
    {
        var width = Math.Max(1, (int)MathF.Round(area.Size.X));
        var height = Math.Max(1, (int)MathF.Round(area.Size.Y));
        if (!_worldTarget.IsAlive || _worldTarget.Width != width || _worldTarget.Height != height)
        {
            CreateTargets(width, height);
        }

        return new GpuRenderPass
        {
            ColorTarget = _worldTarget,
            ClearColor = clearColor,
            DepthTarget = renderer.GetDepthTarget(_worldTarget),
            IsDepthKept = true
        };
    }

    public void Blur(GpuCommands commands, ref Renderer renderer)
    {
        if (!CheckWorldTarget())
        {
            return;
        }

        _drawCount++;
        _isAnythingGlowing = renderer.IsAnythingGlowing;
        if (!_isAnythingGlowing)
        {
            return;
        }

        commands.BeginRenderPass(new GpuRenderPass { ColorTarget = _glowing });
        renderer.DrawGlowing(commands, _spritePipeline);
        commands.EndRenderPass();

        var blurredPixel = Vector2.One / new Vector2(_blurred.Width, _blurred.Height);
        BlurStep(
            commands,
            _shrinkPipeline,
            _glowing,
            _blurred,
            blurredPixel,
            0);
        BlurStep(
            commands,
            _blurPipeline,
            _blurred,
            _blurredAcross,
            new Vector2(blurredPixel.X, 0),
            1);
        BlurStep(
            commands,
            _blurPipeline,
            _blurredAcross,
            _blurred,
            new Vector2(0, blurredPixel.Y),
            2);
    }

    public readonly void Draw(GpuCommands commands)
    {
        if (!CheckWorldTarget())
        {
            return;
        }

        var arguments = new GlowArguments
        {
            Picture = _worldTarget.GpuId,
            BlurredPicture = _blurred.GpuId,
            Sampler = _sampler.GpuId,
            Strength = _isAnythingGlowing ? MaximumStrength : 0
        };
        DrawPicture(
            commands,
            _addPipeline,
            3,
            arguments);
    }

    internal static float GetShare(Glow glow)
    {
        return Math.Clamp(glow.Strength / MaximumStrength, 0, 1);
    }

    private static Result<GpuRenderPipeline> CreatePipeline(
        GpuShader shader,
        ReadOnlySpan<byte> fragmentEntryPoint,
        GpuFormat colorFormat,
        GpuBlend blend)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = fragmentEntryPoint,
            ColorFormat = colorFormat,
            Blend = blend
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

        Checks.Fail("A GlowRenderer has nothing to draw: draw the world in its GetWorldPass first."u8);
        return false;
    }

    private readonly void BlurStep(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        GpuTexture source,
        GpuTexture target,
        Vector2 step,
        int draw)
    {
        var arguments = new GlowArguments
        {
            Picture = source.GpuId,
            Sampler = _sampler.GpuId,
            Step = step
        };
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

    private void CreateTargets(int width, int height)
    {
        GpuDevice.WaitIdle();
        DestroyTargets();
        var pixelsPerBlurredPixel = Math.Max(1, (int)MathF.Round((float)height / BlurredRowCount));
        var blurredWidth = Math.Max(1, width / pixelsPerBlurredPixel);
        var blurredHeight = Math.Max(1, height / pixelsPerBlurredPixel);
        _worldTarget = GpuDevice.CreateRenderTexture(width, height, _colorFormat).Value;
        _glowing = GpuDevice.CreateRenderTexture(width, height, _colorFormat).Value;
        _blurredAcross = GpuDevice.CreateRenderTexture(blurredWidth, blurredHeight, _colorFormat).Value;
        _blurred = GpuDevice.CreateRenderTexture(blurredWidth, blurredHeight, _colorFormat).Value;
    }

    private readonly void DestroyTargets()
    {
        _blurred.Destroy();
        _blurredAcross.Destroy();
        _glowing.Destroy();
        _worldTarget.Destroy();
    }
}
