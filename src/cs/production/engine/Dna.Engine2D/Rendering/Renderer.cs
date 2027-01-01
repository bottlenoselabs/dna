// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public partial struct Renderer
{
    public const int DefaultMaximumSpriteCount = 16_384;

    private const int LargestMaximumSpriteCount = 1_000_000;

    private GpuRenderPipeline _cutOutPipeline;
    private GpuRenderPipeline _blendedPipeline;
    private GpuRenderPipeline _addedPipeline;
    private GpuRenderPipeline _tileMapPipeline;
    private GpuSampler _sampler;
    private GpuTexture _depthTarget;
    private int _maximumSpriteCount;
    private bool _isFullLogged;
    private bool _isTileMapsFullLogged;

    public readonly bool IsAlive => _sampler.IsAlive;

    public readonly int MaximumSpriteCount => _maximumSpriteCount;

    public static Result<Renderer> Create(GpuPixelFormat colorFormat)
    {
        return Create(colorFormat, default);
    }

    public static Result<Renderer> Create(GpuPixelFormat colorFormat, in RendererOptions options)
    {
        var maximumSpriteCount = options.MaximumSpriteCount == 0 ? DefaultMaximumSpriteCount : options.MaximumSpriteCount;
        if (maximumSpriteCount is < 1 or > LargestMaximumSpriteCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A Renderer can draw from 1 to {0} sprites in a frame, and {1} were asked for."u8, LargestMaximumSpriteCount, maximumSpriteCount);
        }

        var sampler = Gpu.CreateSampler(new GpuSamplerOptions { Filter = options.Filter });
        if (sampler.IsError)
        {
            return sampler.Error;
        }

        var shader = GpuShader.ReadFromFile("Dna/Engine2D/Rendering/Sprites.shader"u8);
        var cutOutOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "cutOutFragmentMain"u8,
            ColorFormat = colorFormat,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var cutOutPipeline = Gpu.CreateRenderPipeline(cutOutOptions);
        if (cutOutPipeline.IsError)
        {
            shader.Destroy();
            sampler.Value.Destroy();
            return cutOutPipeline.Error;
        }

        var blendedPipeline = CreateBlendedPipeline(shader, colorFormat, GpuBlend.Alpha);
        if (blendedPipeline.IsError)
        {
            shader.Destroy();
            cutOutPipeline.Value.Destroy();
            sampler.Value.Destroy();
            return blendedPipeline.Error;
        }

        var addedPipeline = CreateBlendedPipeline(shader, colorFormat, GpuBlend.Add);
        shader.Destroy();
        if (addedPipeline.IsError)
        {
            blendedPipeline.Value.Destroy();
            cutOutPipeline.Value.Destroy();
            sampler.Value.Destroy();
            return addedPipeline.Error;
        }

        var tileMapShader = GpuShader.ReadFromFile("Dna/Engine2D/Rendering/TileMaps.shader"u8);
        var tileMapPipeline = CreateTileMapPipeline(tileMapShader, colorFormat);
        tileMapShader.Destroy();
        if (tileMapPipeline.IsError)
        {
            addedPipeline.Value.Destroy();
            blendedPipeline.Value.Destroy();
            cutOutPipeline.Value.Destroy();
            sampler.Value.Destroy();
            return tileMapPipeline.Error;
        }

        return new Renderer
        {
            _cutOutPipeline = cutOutPipeline.Value,
            _blendedPipeline = blendedPipeline.Value,
            _addedPipeline = addedPipeline.Value,
            _tileMapPipeline = tileMapPipeline.Value,
            _sampler = sampler.Value,
            _maximumSpriteCount = maximumSpriteCount
        };
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        _depthTarget.Destroy();
        _sampler.Destroy();
        _tileMapPipeline.Destroy();
        _addedPipeline.Destroy();
        _blendedPipeline.Destroy();
        _cutOutPipeline.Destroy();
        this = default;
    }

    public GpuTexture GetDepthTarget(GpuTexture renderTarget)
    {
        if (_depthTarget.IsAlive && _depthTarget.Width == renderTarget.Width && _depthTarget.Height == renderTarget.Height)
        {
            return _depthTarget;
        }

        Gpu.WaitIdle();
        _depthTarget.Destroy();
        _depthTarget = Gpu.CreateRenderTexture(renderTarget.Width, renderTarget.Height, GpuPixelFormat.Depth32Float).Value;
        return _depthTarget;
    }

    public WorldFrameDrawer CreateFrameDrawer(
        World world,
        Camera camera,
        float stepFraction,
        MemoryAllocatorLinearCpu memoryCpu,
        MemoryAllocatorLinearGpu memoryGpu)
    {
        if (camera.Size.X <= 0 || camera.Size.Y <= 0)
        {
            Checks.Fail("A Camera needs a Size above zero to draw with: how much of the world it shows."u8);
            return default;
        }

        Profiler.Begin("Sprites"u8, budgetShare: 0.06f);
        var sprites = memoryGpu.CreateArray<SpriteInstance>(CountSprites(world));
        var keys = memoryCpu.CreateArrayFrozen<ulong>(sprites.Count);
        var order = memoryCpu.CreateArrayFrozen<uint>(sprites.Count);
        var glowShares = memoryCpu.CreateArrayFrozen<float>(sprites.Count);
        var spriteCount = WriteSprites(
            world,
            camera.Position,
            stepFraction,
            sprites.AsSpan(),
            keys.AsSpan(),
            order.AsSpan(),
            glowShares.AsSpan(),
            out var cutOutCount,
            out var glowingCount);
        Profiler.End();
        return new WorldFrameDrawer
        {
            CutOutPipeline = _cutOutPipeline,
            BlendedPipeline = _blendedPipeline,
            AddedPipeline = _addedPipeline,
            TileMapPipeline = _tileMapPipeline,
            SamplerId = _sampler.GpuId,
            CameraPosition = camera.Position,
            WorldToScreen = new Vector2(2) / camera.Size,
            Sprites = sprites.GetGpuSpan(),
            Keys = keys,
            Order = order,
            GlowShares = glowShares,
            SpriteCount = spriteCount,
            CutOutCount = cutOutCount,
            GlowingCount = glowingCount,
            TileMaps = CreateTileMapDraws(
                world,
                camera,
                stepFraction,
                memoryCpu,
                memoryGpu)
        };
    }

    private static Result<GpuRenderPipeline> CreateBlendedPipeline(
        GpuShader shader,
        GpuPixelFormat colorFormat,
        GpuBlend blend)
    {
        var options = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "blendedFragmentMain"u8,
            ColorFormat = colorFormat,
            DepthCompare = GpuCompare.GreaterOrEqual,
            Blend = blend
        };
        return Gpu.CreateRenderPipeline(options);
    }

    private static void WriteSprite(
        in WorldTransform worldTransform,
        in Sprite sprite,
        ulong image,
        Vector2 cameraPosition,
        float stepFraction,
        float glowShare,
        ref SpriteInstance instance)
    {
        var matrix = worldTransform.GetDrawnMatrix(stepFraction);
        instance.AcrossWidth = new Vector2(matrix.M11, matrix.M12) * sprite.Size.X;
        instance.UpHeight = new Vector2(matrix.M21, matrix.M22) * sprite.Size.Y;
        instance.Middle = new Vector2(matrix.M31, matrix.M32) + (cameraPosition * worldTransform.CameraShare);
        instance.SourceMinimum = sprite.SourceMinimum;
        instance.SourceMaximum = sprite.SourceMaximum;
        instance.Depth = DrawKey.GetGpuDepth(worldTransform.Depth);
        instance.GlowShare = glowShare;
        instance.Image = image;
    }

    private readonly int CountSprites(World world)
    {
        return Math.Min(world.Query<WorldTransform, Sprite>().Count, _maximumSpriteCount);
    }

    private int WriteSprites(
        World world,
        Vector2 cameraPosition,
        float stepFraction,
        Span<SpriteInstance> instances,
        Span<ulong> keys,
        Span<uint> order,
        Span<float> glowShares,
        out int cutOutCount,
        out int glowingCount)
    {
        var spriteCount = 0;
        cutOutCount = 0;
        glowingCount = 0;
        if (instances.IsEmpty || !world.Has<SpriteImages>())
        {
            return 0;
        }

        ref readonly var images = ref world.Get<SpriteImages>();
        foreach (var table in world.Query<WorldTransform, Sprite>())
        {
            ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
            ReadOnlySpan<Sprite> sprites = table.GetSpan<Sprite>();
            ReadOnlySpan<Glow> glows = table.Has<Glow>() ? table.GetSpan<Glow>() : default;
            var entities = table.GetEntities();
            for (var row = 0; row < sprites.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                ref readonly var sprite = ref sprites[row];
                var image = images.GetGpuId(sprite.Image);
                if (worldTransform.IsHidden || image == 0)
                {
                    continue;
                }

                if (spriteCount == _maximumSpriteCount)
                {
                    LogFull();
                    break;
                }

                var glowShare = glows.IsEmpty ? 0 : GlowRenderer.GetShare(glows[row]);
                glowShares[spriteCount] = glowShare;
                glowingCount += glowShare > 0 ? 1 : 0;
                WriteSprite(
                    worldTransform,
                    sprite,
                    image,
                    cameraPosition,
                    stepFraction,
                    glowShare,
                    ref instances[spriteCount]);
                keys[spriteCount] = DrawKey.Create(sprite.Blend, worldTransform.Depth, entities[row].Slot);
                order[spriteCount] = (uint)spriteCount;
                cutOutCount += sprite.Blend == GpuBlend.None ? 1 : 0;
                spriteCount++;
            }
        }

        return spriteCount;
    }

    private void LogFull()
    {
        if (_isFullLogged)
        {
            return;
        }

        _isFullLogged = true;
        Log.Warning("A Renderer has {0} sprites in a frame, as many as it was made for, so it leaves out the rest: give Renderer.Create a larger count."u8, _maximumSpriteCount);
    }
}
