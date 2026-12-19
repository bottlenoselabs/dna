#include "Dna.slang"

struct UiQuad
{
    float2 topLeft;
    float2 bottomRight;
    float2 shapeTopLeft;
    float2 shapeBottomRight;
    float4 cornerRadii;
    float4 color;
    float4 borderColor;
    float borderWidth;
    uint glyph;
    uint isFilled;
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
    float2 shapePixel;
    nointerpolation float2 shapeSize;
    nointerpolation float4 cornerRadii;
    nointerpolation float4 color;
    nointerpolation float4 borderColor;
    nointerpolation float borderWidth;
    nointerpolation uint glyph;
    nointerpolation uint isFilled;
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

float4 toTargetColor(float4 color)
{
    float3 linearColor = toLinear(color.rgb);
    return float4(ui.convertsToLinear != 0 ? linearColor : color.rgb, color.a);
}

bool isGlyphPixel(uint glyph, int2 pixel)
{
    if (pixel.x < 0 || pixel.y < 0 || pixel.x >= glyphWidth || pixel.y >= glyphHeight)
    {
        return false;
    }

    uint bit = pixel.y * glyphWidth + pixel.x;
    uint bits = ui.glyphs[glyph * wordsPerGlyph + bit / 32];
    return ((bits >> (bit % 32)) & 1) != 0;
}

float distanceToEdge(float2 shapePixel, float2 shapeSize, float4 cornerRadii)
{
    float2 halfSize = shapeSize / 2;
    float2 fromCenter = shapePixel - halfSize;
    float2 topOrBottom = fromCenter.y < 0 ? cornerRadii.xy : cornerRadii.wz;
    float radius = fromCenter.x < 0 ? topOrBottom.x : topOrBottom.y;
    float2 pastCorner = abs(fromCenter) - halfSize + radius;
    float outside = length(max(pastCorner, 0));
    float inside = min(max(pastCorner.x, pastCorner.y), 0);
    return outside + inside - radius;
}

[shader("vertex")]
Rasterized vertexMain(uint vertexIndex : SV_VertexID)
{
    UiQuad quad = ui.quads[vertexIndex / verticesPerQuad];
    float2 corner = corners[vertexIndex % verticesPerQuad];
    float2 screenPixel = lerp(quad.topLeft, quad.bottomRight, corner);
    float2 clip = screenPixel / ui.screenSize * 2 - 1;
    float2 shapeSize = quad.shapeBottomRight - quad.shapeTopLeft;

    Rasterized rasterized;
    rasterized.position = float4(clip.x, -clip.y, 0, 1);
    rasterized.shapePixel = screenPixel - quad.shapeTopLeft;
    rasterized.shapeSize = shapeSize;
    rasterized.cornerRadii = min(quad.cornerRadii, min(shapeSize.x, shapeSize.y) / 2);
    rasterized.color = toTargetColor(quad.color);
    rasterized.borderColor = toTargetColor(quad.borderColor);
    rasterized.borderWidth = quad.borderWidth;
    rasterized.glyph = quad.glyph;
    rasterized.isFilled = quad.isFilled;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    if (rasterized.isFilled == 0)
    {
        int2 glyphPixel = int2(floor(rasterized.shapePixel / ui.scale));
        if (!isGlyphPixel(rasterized.glyph, glyphPixel))
        {
            discard;
        }

        return rasterized.color;
    }

    float distance = distanceToEdge(rasterized.shapePixel, rasterized.shapeSize, rasterized.cornerRadii);
    float coverage = saturate(0.5 - distance);
    float border = rasterized.borderWidth > 0 ? saturate(0.5 + distance + rasterized.borderWidth) : 0;
    float4 color = lerp(rasterized.color, rasterized.borderColor, border);
    return float4(color.rgb, color.a * coverage);
}
