// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public partial struct Renderer
{
    public const int DefaultMaximumSpriteCount = 16_384;

    private const int LargestMaximumSpriteCount = 1_000_000;
    private const int VerticesPerSprite = 6;

    private GpuRenderPipeline _cutOutPipeline;
    private GpuRenderPipeline _blendedPipeline;
    private GpuRenderPipeline _tileMapPipeline;
    private GpuSampler _sampler;
    private GpuTexture _depthTarget;
    private ArrayFrozen<ulong> _keys;
    private ArrayFrozen<uint> _order;
    private ArrayFrozen<ulong> _keysScratch;
    private ArrayFrozen<uint> _orderScratch;
    private ArrayFrozen<float> _glowShares;
    private int _glowingCount;
    private ulong _glowingArguments;
    private int _maximumSpriteCount;
    private bool _isFullLogged;
    private bool _isTileMapsFullLogged;

    public readonly bool IsAlive => _sampler.IsAlive;

    public readonly int MaximumSpriteCount => _maximumSpriteCount;

    internal readonly bool IsAnythingGlowing => _glowingCount > 0;

    public static Result<Renderer> Create(GpuFormat colorFormat)
    {
        return Create(colorFormat, default);
    }

    public static Result<Renderer> Create(GpuFormat colorFormat, in RendererOptions options)
    {
        var maximumSpriteCount = options.MaximumSpriteCount == 0 ? DefaultMaximumSpriteCount : options.MaximumSpriteCount;
        if (maximumSpriteCount is < 1 or > LargestMaximumSpriteCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A Renderer can draw from 1 to {0} sprites in a frame, and {1} were asked for."u8, LargestMaximumSpriteCount, maximumSpriteCount);
        }

        var sampler = GpuDevice.CreateSampler(new GpuSamplerOptions { Filter = options.Filter });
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
        var cutOutPipeline = GpuDevice.CreateRenderPipeline(cutOutOptions);
        if (cutOutPipeline.IsError)
        {
            shader.Destroy();
            sampler.Value.Destroy();
            return cutOutPipeline.Error;
        }

        var blendedOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "blendedFragmentMain"u8,
            ColorFormat = colorFormat,
            DepthCompare = GpuCompare.GreaterOrEqual,
            Blend = GpuBlend.Alpha
        };
        var blendedPipeline = GpuDevice.CreateRenderPipeline(blendedOptions);
        shader.Destroy();
        if (blendedPipeline.IsError)
        {
            cutOutPipeline.Value.Destroy();
            sampler.Value.Destroy();
            return blendedPipeline.Error;
        }

        var tileMapShader = GpuShader.ReadFromFile("Dna/Engine2D/Rendering/TileMaps.shader"u8);
        var tileMapPipeline = CreateTileMapPipeline(tileMapShader, colorFormat);
        tileMapShader.Destroy();
        if (tileMapPipeline.IsError)
        {
            blendedPipeline.Value.Destroy();
            cutOutPipeline.Value.Destroy();
            sampler.Value.Destroy();
            return tileMapPipeline.Error;
        }

        return new Renderer
        {
            _cutOutPipeline = cutOutPipeline.Value,
            _blendedPipeline = blendedPipeline.Value,
            _tileMapPipeline = tileMapPipeline.Value,
            _sampler = sampler.Value,
            _keys = ArrayFrozen.Create<ulong>(Memory.Allocator, maximumSpriteCount),
            _order = ArrayFrozen.Create<uint>(Memory.Allocator, maximumSpriteCount),
            _keysScratch = ArrayFrozen.Create<ulong>(Memory.Allocator, maximumSpriteCount),
            _orderScratch = ArrayFrozen.Create<uint>(Memory.Allocator, maximumSpriteCount),
            _glowShares = ArrayFrozen.Create<float>(Memory.Allocator, maximumSpriteCount),
            _maximumSpriteCount = maximumSpriteCount
        };
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        _glowShares.Destroy();
        _orderScratch.Destroy();
        _keysScratch.Destroy();
        _order.Destroy();
        _keys.Destroy();
        _depthTarget.Destroy();
        _sampler.Destroy();
        _tileMapPipeline.Destroy();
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

        GpuDevice.WaitIdle();
        _depthTarget.Destroy();
        _depthTarget = GpuDevice.CreateRenderTexture(renderTarget.Width, renderTarget.Height, GpuFormat.Depth32Float).Value;
        return _depthTarget;
    }

    public void Draw(
        GpuCommands commands,
        World world,
        Camera camera,
        float stepFraction)
    {
        if (camera.Size.X <= 0 || camera.Size.Y <= 0)
        {
            Checks.Fail("A Camera needs a Size above zero to draw with: how much of the world it shows."u8);
            return;
        }

        Profiler.Begin("Sprites"u8, budgetShare: 0.06f);
        var sprites = commands.MemoryGpu.CreateArray<SpriteInstance>(CountSprites(world));
        var spriteCount = WriteSprites(
            world,
            camera.Position,
            stepFraction,
            sprites.AsSpan(),
            out var cutOutCount);
        Profiler.End();
        var order = commands.MemoryGpu.CreateArray<uint>(spriteCount);
        if (!order.IsAlive)
        {
            _glowingCount = 0;
        }
        else if (spriteCount > 0)
        {
            Profiler.Begin("Draw order"u8, budgetShare: 0.018f);
            Sorting.SortByKey(
                _keys.AsSpan()[..spriteCount],
                _order.AsSpan()[..spriteCount],
                _keysScratch.AsSpan(),
                _orderScratch.AsSpan());
            _order.AsSpan()[..spriteCount].CopyTo(order.AsSpan());
            Profiler.End();
            WriteGlowing(
                commands,
                sprites.GetGpuSpan(),
                spriteCount,
                camera);
            DrawSprites(
                commands,
                _cutOutPipeline,
                sprites.GetGpuSpan(),
                order.GetGpuSpan(0, cutOutCount),
                camera);
        }

        DrawTileMaps(
            commands,
            world,
            camera,
            stepFraction);
        if (order.IsAlive)
        {
            DrawSprites(
                commands,
                _blendedPipeline,
                sprites.GetGpuSpan(),
                order.GetGpuSpan(cutOutCount, spriteCount - cutOutCount),
                camera);
        }
    }

    internal void DrawGlowing(GpuCommands commands, GpuRenderPipeline pipeline)
    {
        commands.BindPipeline(pipeline);
        commands.Draw(_glowingArguments, VerticesPerSprite, _glowingCount);
        _glowingCount = 0;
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
        out int cutOutCount)
    {
        var spriteCount = 0;
        var glowShares = _glowShares.AsSpan();
        var keys = _keys.AsSpan();
        var order = _order.AsSpan();
        _glowingCount = 0;
        cutOutCount = 0;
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
                _glowingCount += glowShare > 0 ? 1 : 0;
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

    private void WriteGlowing(
        GpuCommands commands,
        GpuSpan<SpriteInstance> sprites,
        int spriteCount,
        Camera camera)
    {
        if (_glowingCount == 0)
        {
            return;
        }

        var glowingOrder = commands.MemoryGpu.CreateArray<uint>(_glowingCount);
        if (!glowingOrder.IsAlive)
        {
            _glowingCount = 0;
            return;
        }

        WriteGlowingOrder(_order.AsSpan()[..spriteCount], glowingOrder.AsSpan());
        var values = CreateArguments(sprites, glowingOrder.GetGpuSpan(), camera);
        values.WorldDepth = _depthTarget.GpuId;
        var arguments = commands.MemoryGpu.CreateArguments(values);
        _glowingArguments = arguments.GpuAddress;
        _glowingCount = arguments.IsAlive ? _glowingCount : 0;
    }

    private readonly void WriteGlowingOrder(ReadOnlySpan<uint> order, Span<uint> glowingOrder)
    {
        ReadOnlySpan<float> glowShares = _glowShares.AsSpan();
        var glowingCount = 0;
        foreach (var sprite in order)
        {
            if (glowShares[(int)sprite] > 0)
            {
                glowingOrder[glowingCount] = sprite;
                glowingCount++;
            }
        }
    }

    private readonly void DrawSprites(
        GpuCommands commands,
        GpuRenderPipeline pipeline,
        GpuSpan<SpriteInstance> sprites,
        GpuSpan<uint> order,
        Camera camera)
    {
        if (order.Count == 0)
        {
            return;
        }

        var arguments = commands.MemoryGpu.CreateArguments(CreateArguments(sprites, order, camera));
        if (arguments.IsAlive)
        {
            commands.BindPipeline(pipeline);
            commands.Draw(arguments.GpuAddress, VerticesPerSprite, order.Count);
        }
    }

    private readonly SpriteArguments CreateArguments(
        GpuSpan<SpriteInstance> sprites,
        GpuSpan<uint> order,
        Camera camera)
    {
        return new SpriteArguments
        {
            Sprites = sprites,
            Order = order,
            CameraPosition = camera.Position,
            WorldToScreen = new Vector2(2) / camera.Size,
            Sampler = _sampler.GpuId
        };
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
