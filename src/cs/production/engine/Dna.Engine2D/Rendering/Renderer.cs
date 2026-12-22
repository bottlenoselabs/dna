// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public partial struct Renderer
{
    public const int DefaultMaximumSpriteCount = 16_384;

    private const int LargestMaximumSpriteCount = 1_000_000;
    private const int FramesInFlight = 2;
    private const int VerticesPerSprite = 6;
    private const int DrawsPerFrame = 2;
    private const long ArgumentsSize = 256;
    private const long SpritesOffset = TileMapArgumentsOffset + (FramesInFlight * MaximumTileMapCount * ArgumentsSize);

    private GpuHeap _heap;
    private GpuRenderPipeline _cutOutPipeline;
    private GpuRenderPipeline _blendedPipeline;
    private GpuRenderPipeline _tileMapPipeline;
    private GpuSampler _sampler;
    private GpuTexture _depthTarget;
    private MemoryBlock _keys;
    private MemoryBlock _order;
    private MemoryBlock _keysScratch;
    private MemoryBlock _orderScratch;
    private int _maximumSpriteCount;
    private long _drawCount;
    private bool _isFullLogged;
    private bool _isTileMapsFullLogged;

    public readonly bool IsAlive => _heap.IsAlive;

    public readonly int MaximumSpriteCount => _maximumSpriteCount;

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

        var spritesSize = (long)maximumSpriteCount * SpriteInstance.Size;
        var orderSize = (long)maximumSpriteCount * sizeof(uint);
        var heap = GpuDevice.CreateHeap(SpritesOffset + (FramesInFlight * (spritesSize + orderSize)));
        if (heap.IsError)
        {
            sampler.Value.Destroy();
            return heap.Error;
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
            heap.Value.Destroy();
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
            heap.Value.Destroy();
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
            heap.Value.Destroy();
            sampler.Value.Destroy();
            return tileMapPipeline.Error;
        }

        return new Renderer
        {
            _heap = heap.Value,
            _cutOutPipeline = cutOutPipeline.Value,
            _blendedPipeline = blendedPipeline.Value,
            _tileMapPipeline = tileMapPipeline.Value,
            _sampler = sampler.Value,
            _keys = Memory.Allocator.Allocate<ulong>(maximumSpriteCount),
            _order = Memory.Allocator.Allocate<uint>(maximumSpriteCount),
            _keysScratch = Memory.Allocator.Allocate<ulong>(maximumSpriteCount),
            _orderScratch = Memory.Allocator.Allocate<uint>(maximumSpriteCount),
            _maximumSpriteCount = maximumSpriteCount
        };
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        Memory.Allocator.Free(_orderScratch);
        Memory.Allocator.Free(_keysScratch);
        Memory.Allocator.Free(_order);
        Memory.Allocator.Free(_keys);
        _depthTarget.Destroy();
        _sampler.Destroy();
        _tileMapPipeline.Destroy();
        _blendedPipeline.Destroy();
        _cutOutPipeline.Destroy();
        _heap.Destroy();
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
        Camera camera)
    {
        if (camera.Size.X <= 0 || camera.Size.Y <= 0)
        {
            Checks.Fail("A Camera needs a Size above zero to draw with: how much of the world it shows."u8);
            return;
        }

        var frame = _drawCount % FramesInFlight;
        _drawCount++;
        var spritesOffset = SpritesOffset + (frame * _maximumSpriteCount * SpriteInstance.Size);
        var ordersOffset = SpritesOffset + ((long)FramesInFlight * _maximumSpriteCount * SpriteInstance.Size);
        var orderOffset = ordersOffset + (frame * _maximumSpriteCount * sizeof(uint));
        var keys = _keys.AsSpan<ulong>();
        var order = _order.AsSpan<uint>();

        Profiler.Begin("Sprites"u8, budgetShare: 0.06f);
        var spriteCount = WriteSprites(
            world,
            camera.Position,
            _heap.GetSpan<SpriteInstance>(spritesOffset, _maximumSpriteCount),
            keys,
            order,
            out var cutOutCount);
        Profiler.End();
        if (spriteCount > 0)
        {
            Profiler.Begin("Draw order"u8, budgetShare: 0.018f);
            Sorting.SortByKey(
                keys[..spriteCount],
                order[..spriteCount],
                _keysScratch.AsSpan<ulong>(),
                _orderScratch.AsSpan<uint>());
            order[..spriteCount].CopyTo(_heap.GetSpan<uint>(orderOffset, spriteCount));
            Profiler.End();
        }

        var argumentsOffset = frame * DrawsPerFrame * ArgumentsSize;
        if (cutOutCount > 0)
        {
            WriteArguments(
                argumentsOffset,
                spritesOffset,
                orderOffset,
                cutOutCount,
                camera);
            commands.BindPipeline(_cutOutPipeline);
            commands.Draw(_heap.GpuAddressAt(argumentsOffset), VerticesPerSprite, cutOutCount);
        }

        DrawTileMaps(
            commands,
            world,
            camera,
            frame);

        var blendedCount = spriteCount - cutOutCount;
        if (blendedCount > 0)
        {
            var blendedArgumentsOffset = argumentsOffset + ArgumentsSize;
            WriteArguments(
                blendedArgumentsOffset,
                spritesOffset,
                orderOffset + (cutOutCount * sizeof(uint)),
                blendedCount,
                camera);
            commands.BindPipeline(_blendedPipeline);
            commands.Draw(_heap.GpuAddressAt(blendedArgumentsOffset), VerticesPerSprite, blendedCount);
        }
    }

    private static void WriteSprite(
        in WorldTransform worldTransform,
        in Sprite sprite,
        Vector2 cameraPosition,
        ref SpriteInstance instance)
    {
        ref readonly var matrix = ref worldTransform.Matrix;
        instance.AcrossWidth = new Vector2(matrix.M11, matrix.M12) * sprite.Size.X;
        instance.UpHeight = new Vector2(matrix.M21, matrix.M22) * sprite.Size.Y;
        instance.Middle = new Vector2(matrix.M31, matrix.M32) + (cameraPosition * worldTransform.CameraShare);
        instance.SourceMinimum = sprite.SourceMinimum;
        instance.SourceMaximum = sprite.SourceMaximum;
        instance.Depth = DrawKey.GetGpuDepth(worldTransform.Depth);
        instance.Padding = 0;
        instance.Picture = sprite.Picture;
    }

    private int WriteSprites(
        World world,
        Vector2 cameraPosition,
        Span<SpriteInstance> instances,
        Span<ulong> keys,
        Span<uint> order,
        out int cutOutCount)
    {
        var spriteCount = 0;
        cutOutCount = 0;
        foreach (var table in world.Query<WorldTransform, Sprite>())
        {
            ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
            ReadOnlySpan<Sprite> sprites = table.GetSpan<Sprite>();
            var entities = table.GetEntities();
            for (var row = 0; row < sprites.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                ref readonly var sprite = ref sprites[row];
                if (worldTransform.IsHidden || sprite.Picture == 0)
                {
                    continue;
                }

                if (spriteCount == _maximumSpriteCount)
                {
                    LogFull();
                    break;
                }

                WriteSprite(
                    worldTransform,
                    sprite,
                    cameraPosition,
                    ref instances[spriteCount]);
                keys[spriteCount] = DrawKey.Create(sprite.Blend, worldTransform.Depth, entities[row].Slot);
                order[spriteCount] = (uint)spriteCount;
                cutOutCount += sprite.Blend == GpuBlend.None ? 1 : 0;
                spriteCount++;
            }
        }

        return spriteCount;
    }

    private readonly void WriteArguments(
        long argumentsOffset,
        long spritesOffset,
        long orderOffset,
        int drawnCount,
        Camera camera)
    {
        _heap.Get<SpriteArguments>(argumentsOffset) = new SpriteArguments
        {
            Sprites = _heap.GetGpuSpan<SpriteInstance>(spritesOffset, _maximumSpriteCount),
            Order = _heap.GetGpuSpan<uint>(orderOffset, drawnCount),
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
