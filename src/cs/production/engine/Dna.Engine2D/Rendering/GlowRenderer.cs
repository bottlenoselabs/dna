// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct GlowRenderer
{
    public const float MaximumStrength = 4;
    public const GpuPixelFormat WorldFormat = GpuPixelFormat.Rgba16Float;

    private const int BlurredRowCount = 180;

    private GpuSampler _sampler;
    private GpuRenderPipeline _spritePipeline;
    private GpuRenderPipeline _shrinkPipeline;
    private GpuRenderPipeline _blurPipeline;
    private GpuRenderPipeline _addPipeline;
    private GpuTexture _worldTarget;
    private GpuTexture _glowing;
    private GpuTexture _blurredAcross;
    private GpuTexture _blurred;
    private GpuPixelFormat _colorFormat;

    public readonly bool IsAlive => _sampler.IsAlive;

    public static Result<GlowRenderer> Create(GpuPixelFormat colorFormat)
    {
        var sampler = Gpu.CreateSampler(new GpuSamplerOptions { Filter = GpuFilter.Linear });
        if (sampler.IsError)
        {
            return sampler.Error;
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
            sampler.Value.Destroy();
            return spritePipeline.IsError ? spritePipeline.Error
                : shrinkPipeline.IsError ? shrinkPipeline.Error
                : blurPipeline.IsError ? blurPipeline.Error
                : addPipeline.Error;
        }

        return new GlowRenderer
        {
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
        this = default;
    }

    public GlowFrameDrawer CreateFrameDrawer(
        ref Renderer renderer,
        GpuViewport area,
        Color clearColor)
    {
        var width = Math.Max(1, (int)MathF.Round(area.Size.X));
        var height = Math.Max(1, (int)MathF.Round(area.Size.Y));
        if (!_worldTarget.IsAlive || _worldTarget.Width != width || _worldTarget.Height != height)
        {
            CreateTargets(width, height);
        }

        var worldPass = new GpuRenderPass
        {
            ColorTarget = _worldTarget,
            ClearColor = clearColor,
            DepthTarget = renderer.GetDepthTarget(_worldTarget),
            IsDepthKept = true
        };
        return new GlowFrameDrawer
        {
            WorldPass = worldPass,
            SpritePipeline = _spritePipeline,
            ShrinkPipeline = _shrinkPipeline,
            BlurPipeline = _blurPipeline,
            AddPipeline = _addPipeline,
            SamplerId = _sampler.GpuId,
            Glowing = _glowing,
            BlurredAcross = _blurredAcross,
            Blurred = _blurred
        };
    }

    internal static float GetShare(Glow glow)
    {
        return Math.Clamp(glow.Strength / MaximumStrength, 0, 1);
    }

    private static Result<GpuRenderPipeline> CreatePipeline(
        GpuShader shader,
        StringSpan fragmentEntryPoint,
        GpuPixelFormat colorFormat,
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
        return Gpu.CreateRenderPipeline(options);
    }

    private static void DestroyMade(in Result<GpuRenderPipeline> pipeline)
    {
        if (!pipeline.IsError)
        {
            pipeline.Value.Destroy();
        }
    }

    private void CreateTargets(int width, int height)
    {
        Gpu.WaitIdle();
        DestroyTargets();
        var pixelsPerBlurredPixel = Math.Max(1, (int)MathF.Round((float)height / BlurredRowCount));
        var blurredWidth = Math.Max(1, width / pixelsPerBlurredPixel);
        var blurredHeight = Math.Max(1, height / pixelsPerBlurredPixel);
        _worldTarget = Gpu.CreateRenderTexture(width, height, WorldFormat).Value;
        _glowing = Gpu.CreateRenderTexture(width, height, _colorFormat).Value;
        _blurredAcross = Gpu.CreateRenderTexture(blurredWidth, blurredHeight, _colorFormat).Value;
        _blurred = Gpu.CreateRenderTexture(blurredWidth, blurredHeight, _colorFormat).Value;
    }

    private readonly void DestroyTargets()
    {
        _blurred.Destroy();
        _blurredAcross.Destroy();
        _glowing.Destroy();
        _worldTarget.Destroy();
    }
}
