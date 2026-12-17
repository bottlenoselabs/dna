#include "Dna.slang"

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
    uint2* glyphs;
    PlanetCharacter* characters;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 fontPixel;
    nointerpolation uint2 glyph;
};

static const int glyphWidth = 5;
static const int glyphHeight = 7;
static const int columnWidth = 6;
static const int rowHeight = 10;
static const int margin = 3;
static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };

DNA_ARGUMENTS(TextOnScreen, text);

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

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    const uint verticesPerCharacter = 6;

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

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    const float4 letter = float4(0.9, 0.92, 0.95, 1);
    const float4 outline = float4(0, 0, 0, 1);

    int2 pixel = int2(floor(rasterized.fontPixel));
    if (isLetter(rasterized.glyph, pixel))
    {
        return letter;
    }

    bool isNextToLetter = false;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            isNextToLetter = isNextToLetter || isLetter(rasterized.glyph, pixel + int2(x, y));
        }
    }

    if (!isNextToLetter)
    {
        discard;
    }

    return outline;
}
