// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetPicture
{
    private const int FramesInFlight = 2;
    private const int VerticesPerTile = 30;
    private const int VerticesPerCloud = 6;
    private const long GlobeSize = 256;
    private const long CellNumbersSize = PlanetGrid.CellCount * 4L;
    private const long TilesOffset = 1024;
    private const long TilesSize = PlanetGrid.CellCount * 64L;
    private const long HeightsOffset = TilesOffset + TilesSize;
    private const long NeighborsOffset = HeightsOffset + CellNumbersSize;
    private const long NeighborsSize = PlanetGrid.CellCount * 16L;
    private const long IceOffset = NeighborsOffset + NeighborsSize;
    private const long CellNumbersPerFrame = 6;
    private const long HeapSize = IceOffset + (FramesInFlight * CellNumbersPerFrame * CellNumbersSize);


    private static readonly Vector4 SpaceColor = new(0.004f, 0.005f, 0.012f, 1);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private GpuRenderPipeline _cloudsPipeline;
    private DepthTexture _depthTexture;
    private long _drawCount;

    public static Result<PlanetPicture> Create(in Planet planet)
    {
        var heapResult = GpuDevice.CreateHeap(HeapSize);
        if (heapResult.IsError)
        {
            return heapResult.Error;
        }

        var heap = heapResult.Value;
        WriteTiles(heap.GetSpan<PlanetTile>(TilesOffset, PlanetGrid.CellCount));
        planet.Heights.AsSpan().CopyTo(heap.GetSpan<float>(HeightsOffset, PlanetGrid.CellCount));
        planet.Neighbors.CopyTo(heap.GetSpan<PlanetNeighbors>(NeighborsOffset, PlanetGrid.CellCount));
        var shader = GpuShader.ReadFromFile("Shaders/Planet.shader"u8);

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
        shader.Destroy();
        if (cloudsPipelineResult.IsError)
        {
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return cloudsPipelineResult.Error;
        }

        var ui = Ui.IsInitialized ? Result.Success : Ui.Initialize(GpuFormat.Bgra8Srgb);
        if (ui.IsError)
        {
            cloudsPipelineResult.Value.Destroy();
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return ui.Error;
        }

        return new PlanetPicture
        {
            _heap = heap,
            _pipeline = pipelineResult.Value,
            _cloudsPipeline = cloudsPipelineResult.Value
        };
    }

    public void Draw(
        GpuCommands commands,
        GpuTexture renderTarget,
        in PlanetCamera camera,
        in Planet planet,
        in PlanetDaylight daylight,
        bool isTemperatureShown,
        bool areCloudsShown)
    {
        var slot = _drawCount % FramesInFlight;
        var globeOffset = slot * GlobeSize;
        var iceOffset = IceOffset + (slot * CellNumbersPerFrame * CellNumbersSize);
        var iceOfDayOffset = iceOffset + CellNumbersSize;
        var plantsOffset = iceOfDayOffset + CellNumbersSize;
        var temperaturesOffset = plantsOffset + CellNumbersSize;
        var cloudsOffset = temperaturesOffset + CellNumbersSize;
        var cloudsOfDayOffset = cloudsOffset + CellNumbersSize;
        var isCloudsDrawn = areCloudsShown && !isTemperatureShown;
        _drawCount++;
        planet.Ice.CopyTo(_heap.GetSpan<float>(iceOffset, PlanetGrid.CellCount));
        planet.IceOfDay.CopyTo(_heap.GetSpan<float>(iceOfDayOffset, PlanetGrid.CellCount));
        planet.Plants.CopyTo(_heap.GetSpan<float>(plantsOffset, PlanetGrid.CellCount));
        if (isTemperatureShown)
        {
            WriteTemperatures(planet, _heap.GetSpan<float>(temperaturesOffset, PlanetGrid.CellCount));
        }

        if (isCloudsDrawn)
        {
            planet.Clouds.CopyTo(_heap.GetSpan<float>(cloudsOffset, PlanetGrid.CellCount));
            planet.CloudsOfDay.CopyTo(_heap.GetSpan<float>(cloudsOfDayOffset, PlanetGrid.CellCount));
        }

        _heap.Get<Globe>(globeOffset) = new Globe
        {
            WorldToScreen = camera.GetWorldToScreen(renderTarget.Width, renderTarget.Height),
            SunDirection = new Vector4(daylight.SunDirection, 0),
            FractionOfAverageDaylight = daylight.FractionOfAverage,
            IsTemperatureShown = isTemperatureShown ? 1 : 0,
            Tiles = _heap.GpuAddressAt(TilesOffset),
            Heights = _heap.GpuAddressAt(HeightsOffset),
            Ice = _heap.GpuAddressAt(iceOffset),
            IceOfDay = _heap.GpuAddressAt(iceOfDayOffset),
            Plants = _heap.GpuAddressAt(plantsOffset),
            Temperatures = _heap.GpuAddressAt(temperaturesOffset),
            Neighbors = _heap.GpuAddressAt(NeighborsOffset),
            Clouds = _heap.GpuAddressAt(cloudsOffset),
            CloudsOfDay = _heap.GpuAddressAt(cloudsOfDayOffset)
        };
        var renderPass = new GpuRenderPass
        {
            ColorTarget = renderTarget,
            ClearColor = SpaceColor,
            DepthTarget = _depthTexture.GetWithSizeOf(renderTarget)
        };
        commands.BeginRenderPass(renderPass);
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(globeOffset), PlanetGrid.CellCount * VerticesPerTile);
        if (isCloudsDrawn)
        {
            commands.BindPipeline(_cloudsPipeline);
            commands.Draw(_heap.GpuAddressAt(globeOffset), PlanetGrid.CellCount * VerticesPerCloud);
        }

        Ui.Draw(commands);
        commands.EndRenderPass();
    }

    private static void WriteTemperatures(in Planet planet, Span<float> temperatures)
    {
        for (var cell = 0; cell < temperatures.Length; cell++)
        {
            temperatures[cell] = planet.GetTemperature(cell);
        }
    }

    private static void WriteTiles(Span<PlanetTile> tiles)
    {
        for (var cell = 0; cell < tiles.Length; cell++)
        {
            tiles[cell] = new PlanetTile
            {
                BottomLeft = new Vector4(PlanetGrid.GetDirection(cell, 0, 0), 0),
                BottomRight = new Vector4(PlanetGrid.GetDirection(cell, 1, 0), 0),
                TopRight = new Vector4(PlanetGrid.GetDirection(cell, 1, 1), 0),
                TopLeft = new Vector4(PlanetGrid.GetDirection(cell, 0, 1), 0)
            };
        }
    }
}
