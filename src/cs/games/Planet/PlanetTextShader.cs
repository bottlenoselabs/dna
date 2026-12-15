// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetTextShader
{
    public static ReadOnlySpan<byte> Source => """
        #include <metal_stdlib>
        using namespace metal;

        struct PlanetCharacter
        {
            int column;
            int row;
            int glyph;
        };

        struct TextOnScreen
        {
            float2 screenSize;
            float pixelsPerFontPixel;
            float unused;
            device const uint2* glyphs;
            device const PlanetCharacter* characters;
        };

        struct Rasterized
        {
            float4 position [[position]];
            float2 fontPixel;
            uint2 glyph [[flat]];
        };

        constant int glyphWidth = 5;
        constant int glyphHeight = 7;
        constant int columnWidth = 6;
        constant int rowHeight = 10;
        constant int margin = 3;

        bool isLetter(uint2 glyph, int2 pixel)
        {
            if (pixel.x < 0 || pixel.y < 0 || pixel.x >= glyphWidth || pixel.y >= glyphHeight)
            {
                return false;
            }

            uint bit = pixel.y * glyphWidth + pixel.x;
            uint bits = bit < 32 ? glyph.x : glyph.y;
            return ((bits >> (bit % 32)) & 1) != 0;
        }

        vertex Rasterized vertexMain(uint vertexIndex [[vertex_id]], constant TextOnScreen& text [[buffer(0)]])
        {
            const uint verticesPerCharacter = 6;
            const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };

            PlanetCharacter character = text.characters[vertexIndex / verticesPerCharacter];
            float2 corner = corners[vertexIndex % verticesPerCharacter];
            float2 outlineSize = float2(glyphWidth + 2, glyphHeight + 2);
            float2 fontPixel = corner * outlineSize - 1;
            float2 topLeft = float2(margin + character.column * columnWidth, margin + character.row * rowHeight);
            float2 screenPixel = (topLeft + fontPixel) * text.pixelsPerFontPixel;
            float2 clip = screenPixel / text.screenSize * 2 - 1;

            Rasterized rasterized;
            rasterized.position = float4(clip.x, -clip.y, 1, 1);
            rasterized.fontPixel = fontPixel;
            rasterized.glyph = text.glyphs[character.glyph];
            return rasterized;
        }

        fragment float4 fragmentMain(Rasterized rasterized [[stage_in]])
        {
            const float4 letter = float4(0.9, 0.92, 0.95, 1);
            const float4 outline = float4(0, 0, 0, 1);

            int2 pixel = int2(floor(rasterized.fontPixel));
            if (isLetter(rasterized.glyph, pixel))
            {
                return letter;
            }

            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    if (isLetter(rasterized.glyph, pixel + int2(x, y)))
                    {
                        return outline;
                    }
                }
            }

            discard_fragment();
            return outline;
        }
        """u8;
}
