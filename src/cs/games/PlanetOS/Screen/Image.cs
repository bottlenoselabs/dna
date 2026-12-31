// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Image
{
    private const int VerticesPerTile = 30;
    private const int VerticesPerCloud = 6;
    private const int VerticesPerArrow = 9;
    private const int VerticesPerGrazer = 6;
    private const int CellsBetweenArrows = 4;
    private const int ArrowCount = Grid.CellCount / (CellsBetweenArrows * CellsBetweenArrows);
    private const long TilesOffset = 0;
    private const long TilesSize = Grid.CellCount * 64L;
    private const long HeightsOffset = TilesOffset + TilesSize;
    private const long NeighborsOffset = HeightsOffset + (Grid.CellCount * 4L);
    private const long HeapSize = NeighborsOffset + (Grid.CellCount * 16L);

    private static readonly ColorSrgb SpaceColor = ColorSrgb.FromHex("#0d0f1d"u8);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private GpuRenderPipeline _cloudsPipeline;
    private GpuRenderPipeline _windPipeline;
    private GpuRenderPipeline _grazersPipeline;
    private SpaceImage _space;
    private DepthTexture _depthTexture;

    public static Result<Image> Create(World world)
    {
        var heapResult = GpuDevice.CreateHeap(HeapSize);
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
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var pipelineResult = GpuDevice.CreateRenderPipeline(pipelineOptions);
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
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var cloudsPipelineResult = GpuDevice.CreateRenderPipeline(cloudsPipelineOptions);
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
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var windPipelineResult = GpuDevice.CreateRenderPipeline(windPipelineOptions);
        if (windPipelineResult.IsError)
        {
            shader.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return windPipelineResult.Error;
        }

        var grazersPipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader,
            VertexEntryPoint = "grazersVertexMain"u8,
            FragmentEntryPoint = "grazersFragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        var grazersPipelineResult = GpuDevice.CreateRenderPipeline(grazersPipelineOptions);
        shader.Destroy();
        if (grazersPipelineResult.IsError)
        {
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return grazersPipelineResult.Error;
        }

        var ui = Ui.IsInitialized ? Result.Success : Ui.Initialize(GpuFormat.Bgra8Srgb);
        if (ui.IsError)
        {
            grazersPipelineResult.Value.Destroy();
            windPipelineResult.Value.Destroy();
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return ui.Error;
        }

        var space = SpaceImage.Create();
        if (space.IsError)
        {
            grazersPipelineResult.Value.Destroy();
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
            _grazersPipeline = grazersPipelineResult.Value,
            _space = space.Value
        };
    }

    public void Destroy()
    {
        _space.Destroy();
        _depthTexture.Destroy();
        _grazersPipeline.Destroy();
        _windPipeline.Destroy();
        _cloudsPipeline.Destroy();
        _pipeline.Destroy();
        _heap.Destroy();
    }

    public void Draw(
        GpuCommands commands,
        GpuTexture renderTarget,
        in GpuViewport gameArea,
        in Camera camera,
        World world,
        in Sky sky,
        in Daylight daylight,
        in CloudDrift cloudDrift,
        in View view)
    {
        var renderPass = new GpuRenderPass
        {
            ColorTarget = renderTarget,
            ClearColor = SpaceColor,
            DepthTarget = _depthTexture.GetMatching(renderTarget)
        };
        commands.BeginRenderPass(renderPass);
        commands.SetViewport(gameArea);
        _space.Draw(
            commands,
            world,
            sky,
            camera,
            gameArea.Size);
        DrawPlanet(
            commands,
            gameArea.Size,
            camera,
            world,
            sky,
            daylight,
            cloudDrift,
            view);
        commands.SetViewport(GpuViewport.Create(renderTarget));
        Ui.Draw(commands);
        commands.EndRenderPass();
    }

    private readonly void DrawPlanet(
        GpuCommands commands,
        Vector2 imageSize,
        in Camera camera,
        World world,
        in Sky sky,
        in Daylight daylight,
        in CloudDrift cloudDrift,
        in View view)
    {
        var arrays = new GlobeArrays(commands.MemoryGpu);
        if (!arrays.IsAlive)
        {
            return;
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
            CloudDriftDays = cloudDrift.Days,
            FirstHungryGrazer = firstHungryGrazer,
            FirstHunter = firstHunter
        };
        var arguments = commands.MemoryGpu.CreateArguments(globe);
        if (!arguments.IsAlive)
        {
            return;
        }

        commands.BindPipeline(_pipeline);
        commands.Draw(arguments.GpuAddress, Grid.CellCount * VerticesPerTile);
        if (grazerCount > 0)
        {
            commands.BindPipeline(_grazersPipeline);
            commands.Draw(arguments.GpuAddress, grazerCount * VerticesPerGrazer);
        }

        if (isCloudsDrawn)
        {
            commands.BindPipeline(_cloudsPipeline);
            commands.Draw(arguments.GpuAddress, Grid.CellCount * VerticesPerCloud);
        }

        if (view.IsWindShown)
        {
            commands.BindPipeline(_windPipeline);
            commands.Draw(arguments.GpuAddress, ArrowCount * VerticesPerArrow);
        }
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
