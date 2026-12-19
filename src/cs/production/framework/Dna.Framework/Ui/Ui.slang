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
    uint index;
    uint kind;
};

struct UiArguments
{
    float2 screenSize;
    float scale;
    float convertsToLinear;
    UiQuad* quads;
    uint* glyphs;
    Texture2D<float4>.Handle icons;
    SamplerState.Handle iconSampler;
    float iconCellSize;
    uint iconColumnCount;
    uint iconRowCount;
    float iconDistanceRange;
    float shadowDeviation;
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
    nointerpolation uint index;
    nointerpolation uint kind;
};

static const uint glyphKind = 0;
static const uint iconKind = 2;
static const uint shadowKind = 3;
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

float getMiddle(float3 values)
{
    float smallerOfTwo = min(values.r, values.g);
    float largerOfTwo = max(values.r, values.g);
    return max(smallerOfTwo, min(largerOfTwo, values.b));
}

float getIconCoverage(uint icon, float2 shapePixel, float2 shapeSize)
{
    float2 cell = float2(icon % ui.iconColumnCount, icon / ui.iconColumnCount);
    float2 cellCount = float2(ui.iconColumnCount, ui.iconRowCount);
    float2 coordinate = (cell + shapePixel / shapeSize) / cellCount;
    float3 distances = ui.icons.SampleLevel(ui.iconSampler, coordinate, 0).rgb;
    float texelsInside = (getMiddle(distances) - 0.5) * ui.iconDistanceRange;
    float pixelsPerTexel = shapeSize.x / ui.iconCellSize;
    return saturate(0.5 + texelsInside * pixelsPerTexel);
}

float2 getBellCurveShareBelow(float2 deviations)
{
    float2 distance = abs(deviations) / sqrt(2.0);
    float2 series = 1 + distance * (0.278393 + distance * (0.230389 + distance * (0.000972 + distance * 0.078108)));
    float2 seriesSquared = series * series;
    float2 shareBeyond = 0.5 / (seriesSquared * seriesSquared);
    return select(deviations < 0, shareBeyond, 1 - shareBeyond);
}

float getShadowCoverage(float2 shapePixel, float2 shapeSize)
{
    float2 shareAfterStart = getBellCurveShareBelow(shapePixel / ui.shadowDeviation);
    float2 shareAfterEnd = getBellCurveShareBelow((shapePixel - shapeSize) / ui.shadowDeviation);
    float2 shareInShape = shareAfterStart - shareAfterEnd;
    return shareInShape.x * shareInShape.y;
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
    rasterized.index = quad.index;
    rasterized.kind = quad.kind;
    return rasterized;
}

[shader("fragment")]
float4 fragmentMain(Rasterized rasterized) : SV_Target
{
    if (rasterized.kind == glyphKind)
    {
        int2 glyphPixel = int2(floor(rasterized.shapePixel / ui.scale));
        if (!isGlyphPixel(rasterized.index, glyphPixel))
        {
            discard;
        }

        return rasterized.color;
    }

    if (rasterized.kind == iconKind)
    {
        float inked = getIconCoverage(rasterized.index, rasterized.shapePixel, rasterized.shapeSize);
        return float4(rasterized.color.rgb, rasterized.color.a * inked);
    }

    if (rasterized.kind == shadowKind)
    {
        float shaded = getShadowCoverage(rasterized.shapePixel, rasterized.shapeSize);
        return float4(rasterized.color.rgb, rasterized.color.a * shaded);
    }

    float distance = distanceToEdge(rasterized.shapePixel, rasterized.shapeSize, rasterized.cornerRadii);
    float coverage = saturate(0.5 - distance);
    float border = rasterized.borderWidth > 0 ? saturate(0.5 + distance + rasterized.borderWidth) : 0;
    float4 color = lerp(rasterized.color, rasterized.borderColor, border);
    return float4(color.rgb, color.a * coverage);
}
