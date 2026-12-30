// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Image
{
    private const int FramesInFlight = 2;
    private const int VerticesPerTile = 30;
    private const int VerticesPerCloud = 6;
    private const int VerticesPerArrow = 9;
    private const int VerticesPerGrazer = 6;
    private const int MostGrazersDrawn = 16384;
    private const int CellsBetweenArrows = 4;
    private const int ArrowCount = Grid.CellCount / (CellsBetweenArrows * CellsBetweenArrows);
    private const long GlobeSize = 512;
    private const long CellNumbersSize = Grid.CellCount * 4L;
    private const long TilesOffset = 1024;
    private const long TilesSize = Grid.CellCount * 64L;
    private const long HeightsOffset = TilesOffset + TilesSize;
    private const long NeighborsOffset = HeightsOffset + CellNumbersSize;
    private const long NeighborsSize = Grid.CellCount * 16L;
    private const long WindsSize = Grid.CellCount * 16L;
    private const long GrazersSize = MostGrazersDrawn * 16L;
    private const long IceOffset = NeighborsOffset + NeighborsSize;
    private const long CellNumbersPerFrame = 6;
    private const long FrameSize = (CellNumbersPerFrame * CellNumbersSize) + WindsSize + GrazersSize;
    private const long HeapSize = IceOffset + (FramesInFlight * FrameSize);


    private static readonly Vector4 SpaceColor = new(0.004f, 0.005f, 0.012f, 1);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private GpuRenderPipeline _cloudsPipeline;
    private GpuRenderPipeline _windPipeline;
    private GpuRenderPipeline _grazersPipeline;
    private SpaceImage _space;
    private DepthTexture _depthTexture;
    private long _drawCount;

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
        var slot = _drawCount % FramesInFlight;
        var globeOffset = slot * GlobeSize;
        var iceOffset = IceOffset + (slot * FrameSize);
        var iceOfDayOffset = iceOffset + CellNumbersSize;
        var plantsOffset = iceOfDayOffset + CellNumbersSize;
        var temperaturesOffset = plantsOffset + CellNumbersSize;
        var cloudsOffset = temperaturesOffset + CellNumbersSize;
        var cloudsOfDayOffset = cloudsOffset + CellNumbersSize;
        var windsOffset = cloudsOfDayOffset + CellNumbersSize;
        var grazersOffset = windsOffset + WindsSize;
        var isCloudsDrawn = view.AreCloudsShown && !view.IsTemperatureShown;
        _drawCount++;
        ref readonly var cells = ref world.Get<Cells>();
        var table = cells.Table;
        table.GetSpan<Ice>().CopyTo(_heap.GetSpan<Ice>(iceOffset, Grid.CellCount));
        table.GetSpan<IceOfDay>().CopyTo(_heap.GetSpan<IceOfDay>(iceOfDayOffset, Grid.CellCount));
        table.GetSpan<PlantCover>().CopyTo(_heap.GetSpan<PlantCover>(plantsOffset, Grid.CellCount));
        if (view.IsTemperatureShown)
        {
            WriteTemperatures(
                cells,
                world.Get<Climate>().IsEvenStep,
                _heap.GetSpan<float>(temperaturesOffset, Grid.CellCount));
        }

        if (isCloudsDrawn)
        {
            table.GetSpan<CloudCover>().CopyTo(_heap.GetSpan<CloudCover>(cloudsOffset, Grid.CellCount));
            table.GetSpan<CloudsOfDay>().CopyTo(_heap.GetSpan<CloudsOfDay>(cloudsOfDayOffset, Grid.CellCount));
        }

        if (isCloudsDrawn || view.IsWindShown)
        {
            WriteWinds(table.GetSpan<AirMotion>(), _heap.GetSpan<Vector4>(windsOffset, Grid.CellCount));
        }

        var firstHungryGrazer = 0;
        var firstHunter = 0;
        var grazerCount = view.AreGrazersShown ? Grazers.WritePlaces(world, _heap.GetSpan<Vector4>(grazersOffset, MostGrazersDrawn), out firstHungryGrazer, out firstHunter) : 0;
        _heap.Get<Globe>(globeOffset) = new Globe
        {
            WorldToScreen = camera.GetPlanetToScreen(gameArea.Size, sky),
            SunDirection = new Vector4(daylight.SunDirection, 0),
            FractionOfAverageDaylight = daylight.FractionOfAverage,
            IsTemperatureShown = view.IsTemperatureShown ? 1 : 0,
            Tiles = _heap.GetGpuSpan<Tile>(TilesOffset, Grid.CellCount),
            Heights = _heap.GetGpuSpan<float>(HeightsOffset, Grid.CellCount),
            Ice = _heap.GetGpuSpan<Ice>(iceOffset, Grid.CellCount),
            IceOfDay = _heap.GetGpuSpan<IceOfDay>(iceOfDayOffset, Grid.CellCount),
            Plants = _heap.GetGpuSpan<PlantCover>(plantsOffset, Grid.CellCount),
            Temperatures = _heap.GetGpuSpan<float>(temperaturesOffset, Grid.CellCount),
            Neighbors = _heap.GetGpuSpan<Neighbors>(NeighborsOffset, Grid.CellCount),
            Clouds = _heap.GetGpuSpan<CloudCover>(cloudsOffset, Grid.CellCount),
            CloudsOfDay = _heap.GetGpuSpan<CloudsOfDay>(cloudsOfDayOffset, Grid.CellCount),
            Winds = _heap.GetGpuSpan<Vector4>(windsOffset, Grid.CellCount),
            Grazers = _heap.GetGpuSpan<Vector4>(grazersOffset, MostGrazersDrawn),
            CloudDriftDays = cloudDrift.Days,
            FirstHungryGrazer = firstHungryGrazer,
            FirstHunter = firstHunter
        };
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
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(globeOffset), Grid.CellCount * VerticesPerTile);
        if (grazerCount > 0)
        {
            commands.BindPipeline(_grazersPipeline);
            commands.Draw(_heap.GpuAddressAt(globeOffset), grazerCount * VerticesPerGrazer);
        }

        if (isCloudsDrawn)
        {
            commands.BindPipeline(_cloudsPipeline);
            commands.Draw(_heap.GpuAddressAt(globeOffset), Grid.CellCount * VerticesPerCloud);
        }

        if (view.IsWindShown)
        {
            commands.BindPipeline(_windPipeline);
            commands.Draw(_heap.GpuAddressAt(globeOffset), ArrowCount * VerticesPerArrow);
        }

        commands.SetViewport(GpuViewport.Create(renderTarget));
        Ui.Draw(commands);
        commands.EndRenderPass();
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
