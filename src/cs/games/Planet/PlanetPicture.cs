// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetPicture
{
    private const int FramesInFlight = 2;
    private const int VerticesPerTile = 30;
    private const long GlobeSize = 256;
    private const long CellNumbersSize = PlanetGrid.CellCount * 4L;
    private const long TilesOffset = 1024;
    private const long TilesSize = PlanetGrid.CellCount * 64L;
    private const long HeightsOffset = TilesOffset + TilesSize;
    private const long IceOffset = HeightsOffset + CellNumbersSize;
    private const long HeapSize = IceOffset + (FramesInFlight * 2 * CellNumbersSize);

    private const int FontPixelsPerScreen = 360;
    private const float TextMargin = 3;

    private static readonly Vector4 SpaceColor = new(0.004f, 0.005f, 0.012f, 1);
    private static readonly Vector4 PanelColor = new(0.0123f, 0.0283f, 0.0670f, 1);
    private static readonly Vector4 BorderColor = new(0.0601f, 0.0768f, 0.1287f, 1);
    private static readonly Vector4 TextColor = new(1, 1, 1, 1);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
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
        shader.Destroy();
        if (pipelineResult.IsError)
        {
            heap.Destroy();
            return pipelineResult.Error;
        }

        var ui = Ui.IsInitialized ? Result.Success : Ui.Initialize(GpuFormat.Bgra8Srgb);
        if (ui.IsError)
        {
            pipelineResult.Value.Destroy();
            heap.Destroy();
            return ui.Error;
        }

        return new PlanetPicture
        {
            _heap = heap,
            _pipeline = pipelineResult.Value
        };
    }

    public void Draw(
        GpuCommands commands,
        GpuTexture renderTarget,
        in PlanetCamera camera,
        in Planet planet,
        in PlanetDaylight daylight,
        in PlanetNumbers numbers)
    {
        var slot = _drawCount % FramesInFlight;
        var globeOffset = slot * GlobeSize;
        var iceOffset = IceOffset + (slot * 2 * CellNumbersSize);
        var iceOfDayOffset = iceOffset + CellNumbersSize;
        _drawCount++;
        planet.Ice.CopyTo(_heap.GetSpan<float>(iceOffset, PlanetGrid.CellCount));
        planet.IceOfDay.CopyTo(_heap.GetSpan<float>(iceOfDayOffset, PlanetGrid.CellCount));
        _heap.Get<Globe>(globeOffset) = new Globe
        {
            WorldToScreen = camera.GetWorldToScreen(renderTarget.Width, renderTarget.Height),
            SunDirection = new Vector4(daylight.SunDirection, 0),
            FractionOfAverageDaylight = daylight.FractionOfAverage,
            Tiles = _heap.GpuAddressAt(TilesOffset),
            Heights = _heap.GpuAddressAt(HeightsOffset),
            Ice = _heap.GpuAddressAt(iceOffset),
            IceOfDay = _heap.GpuAddressAt(iceOfDayOffset)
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
        DrawNumbers(commands, renderTarget, numbers);
        commands.EndRenderPass();
    }

    private static int GetUiScale(int screenHeight)
    {
        return Math.Max(1, (int)MathF.Round((float)screenHeight / FontPixelsPerScreen));
    }

    private static void DrawNumbers(
        GpuCommands commands,
        GpuTexture renderTarget,
        in PlanetNumbers numbers)
    {
        Ui.BeginFrame(renderTarget.Width, renderTarget.Height, GetUiScale(renderTarget.Height));
        var text = numbers.Text;
        var textPosition = new Vector2(TextMargin * 2);
        var panel = new UiRectangle
        {
            Position = new Vector2(TextMargin),
            Size = Ui.MeasureText(text) + new Vector2(TextMargin * 2)
        };
        var border = new UiRectangle
        {
            Position = panel.Position - Vector2.One,
            Size = panel.Size + new Vector2(2)
        };
        Ui.AddRectangle(border, BorderColor);
        Ui.AddRectangle(panel, PanelColor);
        Ui.AddText(textPosition, text, TextColor);
        Ui.Draw(commands);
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
