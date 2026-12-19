#include "Dna.slang"

struct UiQuad
{
    float2 topLeft;
    float2 bottomRight;
    float2 glyphTopLeft;
    uint glyph;
    uint isFilled;
    float4 color;
};

struct UiArguments
{
    float2 screenSize;
    float scale;
    float convertsToLinear;
    UiQuad* quads;
    uint* glyphs;
};

struct Rasterized
{
    float4 position : SV_Position;
    float2 glyphPixel;
    nointerpolation uint glyph;
    nointerpolation uint isFilled;
    nointerpolation float4 color;
};

static const uint verticesPerQuad = 6;
static const uint glyphWidth = 7;
static const uint glyphHeight = 12;
static const uint wordsPerGlyph = 3;
static const float2 corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };

DNA_ARGUMENTS(UiArguments, ui);

float3 toLinear(float3 srgb)
{
    float3 low = srgb / 12.92;
    float3 high = pow((srgb + 0.055) / 1.055, 2.4);
    return select(srgb <= 0.04045, low, high);
}

bool isFilled(uint glyph, uint isFilled, int2 pixel)
{
    if (isFilled != 0)
    {
        return true;
    }

    if (pixel.x < 0 || pixel.y < 0 || pixel.x >= glyphWidth || pixel.y >= glyphHeight)
    {
        return false;
    }

    uint bit = pixel.y * glyphWidth + pixel.x;
    uint bits = ui.glyphs[glyph * wordsPerGlyph + bit / 32];
    return ((bits >> (bit % 32)) & 1) != 0;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    UiQuad quad = ui.quads[vertexIndex / verticesPerQuad];
    float2 corner = corners[vertexIndex % verticesPerQuad];
    float2 screenPixel = lerp(quad.topLeft, quad.bottomRight, corner);
    float2 clip = screenPixel / ui.screenSize * 2 - 1;

    Rasterized rasterized;
    rasterized.position = float4(clip.x, -clip.y, 0, 1);
    rasterized.glyphPixel = (screenPixel - quad.glyphTopLeft) / ui.scale;
    rasterized.glyph = quad.glyph;
    rasterized.isFilled = quad.isFilled;
    float3 linearColor = toLinear(quad.color.rgb);
    float3 color = ui.convertsToLinear != 0 ? linearColor : quad.color.rgb;
    rasterized.color = float4(color, quad.color.a);
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    int2 pixel = int2(floor(rasterized.glyphPixel));
    if (!isFilled(rasterized.glyph, rasterized.isFilled, pixel))
    {
        discard;
    }

    return rasterized.color;
}
