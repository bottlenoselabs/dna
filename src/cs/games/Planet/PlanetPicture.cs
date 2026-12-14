// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetPicture
{
    private const int FramesInFlight = 2;
    private const int VerticesPerTile = 30;
    private const long GlobeSize = 256;
    private const long TilesOffset = 1024;
    private const long TilesSize = PlanetGrid.CellCount * 64L;
    private const long HeightsOffset = TilesOffset + TilesSize;
    private const long HeapSize = HeightsOffset + (PlanetGrid.CellCount * 4L);

    private static readonly Vector4 SpaceColor = new(0.004f, 0.005f, 0.012f, 1);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private DepthTexture _depthTexture;
    private long _drawCount;

    public static PlanetPicture Create(Planet planet)
    {
        var heap = Gpu.CreateHeap(HeapSize).Value;
        WriteTiles(heap.GetSpan<PlanetTile>(TilesOffset, PlanetGrid.CellCount));
        planet.Heights.AsSpan().CopyTo(heap.GetSpan<float>(HeightsOffset, PlanetGrid.CellCount));
        var pipelineOptions = new GpuRenderPipelineOptions
        {
            ShaderSource = PlanetShader.Source,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.Greater,
            IsDepthWritten = true
        };
        return new PlanetPicture
        {
            _heap = heap,
            _pipeline = Gpu.CreateRenderPipeline(pipelineOptions).Value
        };
    }

    public void Draw(
        GpuCommands commands,
        GpuTexture renderTarget,
        in PlanetCamera camera)
    {
        var globeOffset = _drawCount % FramesInFlight * GlobeSize;
        _drawCount++;
        _heap.Get<Globe>(globeOffset) = new Globe
        {
            WorldToScreen = camera.GetWorldToScreen(renderTarget.Width, renderTarget.Height),
            LightDirection = new Vector4(camera.LightDirection, 0),
            Tiles = _heap.GpuAddressAt(TilesOffset),
            Heights = _heap.GpuAddressAt(HeightsOffset)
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
        commands.EndRenderPass();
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
