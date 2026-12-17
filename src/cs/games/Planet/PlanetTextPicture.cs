// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetTextPicture
{
    private const int FramesInFlight = 2;
    private const int VerticesPerCharacter = 6;
    private const int FontPixelsPerScreen = 360;
    private const long ArgumentsSize = 256;
    private const long GlyphsOffset = FramesInFlight * ArgumentsSize;
    private const long CharactersOffset = 1024;
    private const long CharactersSize = PlanetText.Capacity * 12L;
    private const long HeapSize = CharactersOffset + (FramesInFlight * CharactersSize);

    private GpuHeap _heap;
    private GpuRenderPipeline _pipeline;
    private long _drawCount;

    public static Result<PlanetTextPicture> Create()
    {
        var heapResult = GpuDevice.CreateHeap(HeapSize);
        if (heapResult.IsError)
        {
            return heapResult.Error;
        }

        var heap = heapResult.Value;
        var glyphs = heap.GetSpan<ulong>(GlyphsOffset, PlanetFont.GlyphCount);
        for (var glyph = 0; glyph < glyphs.Length; glyph++)
        {
            glyphs[glyph] = PlanetFont.GetPixels(glyph);
        }

        var shaderOpened = Files.Open(FileFolder.Game, "Shaders/PlanetText.shader"u8);
        if (shaderOpened.IsError)
        {
            heap.Destroy();
            return shaderOpened.Error;
        }

        var shaderFile = shaderOpened.Value;
        var shaderRead = shaderFile.ReadAll(Memory.Allocator, out var shader);
        shaderFile.Close();
        if (shaderRead.IsError)
        {
            heap.Destroy();
            return shaderRead.Error;
        }

        var pipelineOptions = new GpuRenderPipelineOptions
        {
            Shader = shader.Bytes,
            VertexEntryPoint = "vertexMain"u8,
            FragmentEntryPoint = "fragmentMain"u8,
            ColorFormat = GpuFormat.Bgra8Srgb,
            DepthCompare = GpuCompare.None
        };
        var pipelineResult = GpuDevice.CreateRenderPipeline(pipelineOptions);
        Memory.Allocator.Free(shader);
        if (pipelineResult.IsError)
        {
            heap.Destroy();
            return pipelineResult.Error;
        }

        return new PlanetTextPicture
        {
            _heap = heap,
            _pipeline = pipelineResult.Value
        };
    }

    public static float GetPixelsPerFontPixel(int screenHeight)
    {
        return Math.Max(1, MathF.Round((float)screenHeight / FontPixelsPerScreen));
    }

    public void Draw(
        GpuCommands commands,
        GpuTexture renderTarget,
        in PlanetText text)
    {
        var characters = text.Characters;
        if (characters.IsEmpty)
        {
            return;
        }

        var slot = _drawCount % FramesInFlight;
        var argumentsOffset = slot * ArgumentsSize;
        var charactersOffset = CharactersOffset + (slot * CharactersSize);
        _drawCount++;
        characters.CopyTo(_heap.GetSpan<PlanetCharacter>(charactersOffset, characters.Length));
        _heap.Get<TextOnScreen>(argumentsOffset) = new TextOnScreen
        {
            ScreenSize = new Vector2(renderTarget.Width, renderTarget.Height),
            PixelsPerFontPixel = GetPixelsPerFontPixel(renderTarget.Height),
            Glyphs = _heap.GpuAddressAt(GlyphsOffset),
            Characters = _heap.GpuAddressAt(charactersOffset)
        };
        commands.BindPipeline(_pipeline);
        commands.Draw(_heap.GpuAddressAt(argumentsOffset), characters.Length * VerticesPerCharacter);
    }
}
