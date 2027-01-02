// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Image
{
    private const long TilesOffset = 0;
    private const long TilesSize = Grid.CellCount * 64L;
    private const long HeightsOffset = TilesOffset + TilesSize;
    private const long NeighborsOffset = HeightsOffset + (Grid.CellCount * 4L);
    private const long HeapSize = NeighborsOffset + (Grid.CellCount * 16L);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private GpuRenderPipeline _cloudsPipeline;
    private GpuRenderPipeline _windPipeline;
    private GpuRenderPipeline _dotsPipeline;
    private GpuRenderPipeline _modelsPipeline;
    private Model _grazerModel;
    private SpaceImage _space;
    private MultisampledTextures _textures;

    public static Result<Image> Create(World world)
    {
        var heapResult = Gpu.CreateHeap(HeapSize);
        if (heapResult.IsError)
        {
            return heapResult.Error;
        }

        var heap = heapResult.Value;
        WriteTiles(heap.GetSpan<Tile>(TilesOffset, Grid.CellCount));
        ref readonly var cells = ref world.Get<Cells>();
        WriteHeights(cells.Ground, heap.GetSpan<float>(HeightsOffset, Grid.CellCount));
        cells.Neighbors.CopyTo(heap.GetSpan<Neighbors>(NeighborsOffset, Grid.CellCount));
        var shader = GpuShader.ReadFromFile("shaders/planet.shader"u8);

        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuPixelFormat.Bgra8Srgb,
            IsMultisampled = true,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true,
            Cull = GpuCull.Back
        };
        var pipelineResult = Gpu.CreateRenderPipeline(pipelineOptions);
        if (pipelineResult.IsError)
        {
            shader.Destroy();
            heap.Destroy();
            return pipelineResult.Error;
        }

        var cloudsPipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "cloudsVertexMain"u8,
            FragmentEntryPoint = "cloudsFragmentMain"u8,
            ColorFormat = GpuPixelFormat.Bgra8Srgb,
            IsMultisampled = true,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true,
            Blend = GpuBlend.Alpha
        };
        var cloudsPipelineResult = Gpu.CreateRenderPipeline(cloudsPipelineOptions);
        if (cloudsPipelineResult.IsError)
        {
            shader.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return cloudsPipelineResult.Error;
        }

        var windPipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "windVertexMain"u8,
            FragmentEntryPoint = "windFragmentMain"u8,
            ColorFormat = GpuPixelFormat.Bgra8Srgb,
            IsMultisampled = true,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var windPipelineResult = Gpu.CreateRenderPipeline(windPipelineOptions);
        if (windPipelineResult.IsError)
        {
            shader.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return windPipelineResult.Error;
        }

        var dotsPipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "dotsVertexMain"u8,
            FragmentEntryPoint = "dotsFragmentMain"u8,
            ColorFormat = GpuPixelFormat.Bgra8Srgb,
            IsMultisampled = true,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var dotsPipelineResult = Gpu.CreateRenderPipeline(dotsPipelineOptions);
        if (dotsPipelineResult.IsError)
        {
            shader.Destroy();
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return dotsPipelineResult.Error;
        }

        var modelsPipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "modelsVertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuPixelFormat.Bgra8Srgb,
            IsMultisampled = true,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true,
            Cull = GpuCull.Back
        };
        var modelsPipelineResult = Gpu.CreateRenderPipeline(modelsPipelineOptions);
        shader.Destroy();
        if (modelsPipelineResult.IsError)
        {
            dotsPipelineResult.Value.Destroy();
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return modelsPipelineResult.Error;
        }

        var grazerModel = Model.ReadFromFile("models/grazer.model3d"u8);
        if (grazerModel.IsError)
        {
            modelsPipelineResult.Value.Destroy();
            dotsPipelineResult.Value.Destroy();
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return grazerModel.Error;
        }

        var ui = Ui.IsInitialized ? Result.Success : Ui.Initialize(GpuPixelFormat.Bgra8Srgb, new UiOptions { IsMultisampled = true });
        if (ui.IsError)
        {
            grazerModel.Value.Destroy();
            modelsPipelineResult.Value.Destroy();
            dotsPipelineResult.Value.Destroy();
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return ui.Error;
        }

        var space = SpaceImage.Create();
        if (space.IsError)
        {
            grazerModel.Value.Destroy();
            modelsPipelineResult.Value.Destroy();
            dotsPipelineResult.Value.Destroy();
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return space.Error;
        }

        return new Image
        {
            _heap = heap,
            _pipeline = pipelineResult.Value,
            _cloudsPipeline = cloudsPipelineResult.Value,
            _windPipeline = windPipelineResult.Value,
            _dotsPipeline = dotsPipelineResult.Value,
            _modelsPipeline = modelsPipelineResult.Value,
            _grazerModel = grazerModel.Value,
            _space = space.Value
        };
    }

    public void Destroy()
    {
        _space.Destroy();
        _textures.Destroy();
        _grazerModel.Destroy();
        _modelsPipeline.Destroy();
        _dotsPipeline.Destroy();
        _windPipeline.Destroy();
        _cloudsPipeline.Destroy();
        _pipeline.Destroy();
        _heap.Destroy();
    }

    public DrawPlanet CreateDrawJob(
        World world,
        GpuTexture renderTarget,
        in GpuViewport gameArea,
        in Camera camera,
        in Sky sky,
        in Daylight daylight,
        in CloudDrift cloudDrift,
        in View view,
        in AppFrame frame)
    {
        _textures.Match(renderTarget);
        return new DrawPlanet
        {
            Area = gameArea,
            ColorTarget = _textures.Color,
            DepthTarget = _textures.Depth,
            SpaceDrawer = _space.CreateFrameDrawer(
                world,
                sky,
                camera,
                gameArea.Size,
                frame),
            GlobeDrawer = CreateGlobeDrawer(
                world,
                gameArea.Size,
                camera,
                sky,
                daylight,
                cloudDrift,
                view,
                frame.MemoryGpu),
            UiDrawer = Ui.CreateFrameDrawer(frame.MemoryGpu)
        };
    }

    private readonly GlobeFrameDrawer CreateGlobeDrawer(
        World world,
        Vector2 imageSize,
        in Camera camera,
        in Sky sky,
        in Daylight daylight,
        in CloudDrift cloudDrift,
        in View view,
        MemoryAllocatorLinearGpu memory)
    {
        var arrays = new GlobeArrays(memory);
        if (!arrays.IsAlive)
        {
            return default;
        }

        var isCloudsDrawn = view.AreCloudsShown && !view.IsTemperatureShown;
        ref readonly var cells = ref world.Get<Cells>();
        var table = cells.Table;
        table.GetSpan<Ice>().CopyTo(arrays.Ice.AsSpan());
        table.GetSpan<IceOfDay>().CopyTo(arrays.IceOfDay.AsSpan());
        table.GetSpan<PlantCover>().CopyTo(arrays.Plants.AsSpan());
        if (view.IsTemperatureShown)
        {
            WriteTemperatures(cells, world.Get<Climate>().IsEvenStep, arrays.Temperatures.AsSpan());
        }

        if (isCloudsDrawn)
        {
            table.GetSpan<CloudCover>().CopyTo(arrays.Clouds.AsSpan());
            table.GetSpan<CloudsOfDay>().CopyTo(arrays.CloudsOfDay.AsSpan());
        }

        if (isCloudsDrawn || view.IsWindShown)
        {
            WriteWinds(table.GetSpan<AirMotion>(), arrays.Winds.AsSpan());
        }

        var firstHungryGrazer = 0;
        var firstHunter = 0;
        var grazerCount = view.AreGrazersShown ? Grazers.WritePlaces(world, arrays.Grazers.AsSpan(), out firstHungryGrazer, out firstHunter) : 0;
        var modelCount = camera.AreModelsSeen && Gpu.Api != GpuApi.WebGpu ? firstHunter : 0;
        var globe = new Globe
        {
            WorldToScreen = camera.GetPlanetToScreen(imageSize, sky),
            SunDirection = new Vector4(daylight.SunDirection, 0),
            FractionOfAverageDaylight = daylight.FractionOfAverage,
            IsTemperatureShown = view.IsTemperatureShown ? 1 : 0,
            Tiles = _heap.GetGpuSpan<Tile>(TilesOffset, Grid.CellCount),
            Heights = _heap.GetGpuSpan<float>(HeightsOffset, Grid.CellCount),
            Ice = arrays.Ice.GetGpuSpan(),
            IceOfDay = arrays.IceOfDay.GetGpuSpan(),
            Plants = arrays.Plants.GetGpuSpan(),
            Temperatures = arrays.Temperatures.GetGpuSpan(),
            Neighbors = _heap.GetGpuSpan<Neighbors>(NeighborsOffset, Grid.CellCount),
            Clouds = arrays.Clouds.GetGpuSpan(),
            CloudsOfDay = arrays.CloudsOfDay.GetGpuSpan(),
            Winds = arrays.Winds.GetGpuSpan(),
            Grazers = arrays.Grazers.GetGpuSpan(),
            GrazerVertices = _grazerModel.Vertices,
            CloudDriftDays = cloudDrift.Days,
            FirstHungryGrazer = firstHungryGrazer,
            FirstHunter = firstHunter,
            FirstDot = modelCount
        };
        var arguments = memory.CreateArguments(globe);
        return new GlobeFrameDrawer
        {
            TilesPipeline = _pipeline,
            DotsPipeline = _dotsPipeline,
            CloudsPipeline = _cloudsPipeline,
            WindPipeline = _windPipeline,
            Arguments = arguments.IsAlive ? arguments.GpuAddress : 0,
            ModelsPipeline = _modelsPipeline,
            GrazerModel = _grazerModel,
            ModelCount = modelCount,
            DotCount = grazerCount - modelCount,
            AreCloudsDrawn = isCloudsDrawn,
            IsWindDrawn = view.IsWindShown
        };
    }

    private static void WriteHeights(ReadOnlySpan<Ground> ground, Span<float> heights)
    {
        for (var cell = 0; cell < ground.Length; cell++)
        {
            heights[cell] = ground[cell].Height;
        }
    }

    private static void WriteTemperatures(
        in Cells cells,
        bool isEvenStep,
        Span<float> temperatures)
    {
        ReadOnlySpan<Ground> ground = cells.Ground;
        ReadOnlySpan<SeaLevelTemperature> seaLevelTemperatures = cells.Table.GetSpan<SeaLevelTemperature>();
        for (var cell = 0; cell < temperatures.Length; cell++)
        {
            temperatures[cell] = Climate.GetTemperature(seaLevelTemperatures[cell].Get(isEvenStep), ground[cell].Height);
        }
    }

    private static void WriteWinds(ReadOnlySpan<AirMotion> motions, Span<Vector4> radiansPerDay)
    {
        for (var cell = 0; cell < motions.Length; cell++)
        {
            radiansPerDay[cell] = new Vector4(Wind.GetRadiansPerDay(motions[cell].WindVelocity), 0);
        }
    }

    private static void WriteTiles(Span<Tile> tiles)
    {
        for (var cell = 0; cell < tiles.Length; cell++)
        {
            tiles[cell] = new Tile
            {
                BottomLeft = new Vector4(Grid.GetDirection(cell, 0, 0), 0),
                BottomRight = new Vector4(Grid.GetDirection(cell, 1, 0), 0),
                TopRight = new Vector4(Grid.GetDirection(cell, 1, 1), 0),
                TopLeft = new Vector4(Grid.GetDirection(cell, 0, 1), 0)
            };
        }
    }
}
